using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Persistence;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

internal sealed class RegisterInstitutionCommandHandler
    : ICommandHandler<RegisterInstitutionCommand, InstitutionId>
{
    private readonly IInstitutionRepository _institutions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RegisterInstitutionCommandHandler> _logger;

    public RegisterInstitutionCommandHandler(
        IInstitutionRepository institutions,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<RegisterInstitutionCommandHandler> logger)
    {
        _institutions = institutions;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<InstitutionId>> Handle(
        RegisterInstitutionCommand command,
        CancellationToken ct)
    {
        using var activity = InstitutionTelemetry.ActivitySource.StartActivity(
            InstitutionTelemetry.Activities.RegisterInstitution);

        activity?.SetTag(
            InstitutionTelemetry.Tags.Operation,
            "register");

        activity?.SetTag(
            InstitutionTelemetry.Tags.IsMember,
            command.IsMember);

        try
        {
            // 1. Check business uniqueness.
            var alreadyExists =
                await _institutions.ExistsByRoutingNumberAsync(
                    command.RoutingNumber,
                    ct);

            if (alreadyExists)
            {
                activity?.SetTag(
                    InstitutionTelemetry.Tags.Result,
                    InstitutionTelemetry.Results.Duplicate);

                activity?.SetTag(
                    InstitutionTelemetry.Tags.DuplicateSource,
                    InstitutionTelemetry.DuplicateSources.PreCheck);

                return Result.Failure<InstitutionId>(
                    InstitutionApplicationErrors.InstitutionAlreadyExists);
            }

            // 2. Create the domain entity.
            var now = _timeProvider.GetUtcNow();

            var result = Institution.Register(
                command.Name,
                command.RoutingNumber,
                command.IsMember,
                now);

            if (result.IsFailure)
            {
                activity?.SetTag(
                    InstitutionTelemetry.Tags.Result,
                    InstitutionTelemetry.Results.InvalidDomain);

                return Result.Failure<InstitutionId>(result.Error);
            }

            var institution = result.Value;

            // 3. Persist.
            await _institutions.AddAsync(institution, ct);
            await _unitOfWork.SaveChangesAsync(ct);

            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.Success);

            return Result.Success(institution.Id);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (PersistenceConflictException ex)
            when (ex.ConstraintName ==
                  InstitutionPersistenceConstraints.UniqueRoutingNumber)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.Duplicate);

            activity?.SetTag(
                InstitutionTelemetry.Tags.DuplicateSource,
                InstitutionTelemetry.DuplicateSources.UniqueConstraint);

            return Result.Failure<InstitutionId>(
                InstitutionApplicationErrors.InstitutionAlreadyExists);
        }
        catch (DependencyUnavailableException ex)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.DependencyUnavailable);

            RecordException(activity, ex);

            _logger.LogWarning(
                ex,
                "A dependency was unavailable while registering an institution.");

            return Result.Failure<InstitutionId>(
                InstitutionApplicationErrors.DependencyUnavailable);
        }
        catch (Exception ex)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.UnexpectedError);

            RecordException(activity, ex);

            _logger.LogError(
                ex,
                "An unexpected error occurred while registering an institution.");

            throw;
        }
    }

    private static void RecordException(Activity? activity, Exception exception)
    {
        if (activity is null)
            return;

        var tags = new ActivityTagsCollection
        {
            { "exception.type", exception.GetType().FullName },
            { "exception.message", exception.Message },
            { "exception.stacktrace", exception.ToString() }
        };

        activity.AddEvent(new ActivityEvent("exception", tags: tags));
        activity.SetStatus(ActivityStatusCode.Error, exception.Message);
    }
}