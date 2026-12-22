using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Commands;

internal sealed class EnrollInstitutionAsMemberCommandHandler
  : ICommandHandler<EnrollInstitutionAsMemberCommand, InstitutionId>
{
  private readonly IInstitutionRepository _institutions;
  private readonly IUnitOfWork _unitOfWork;
  private readonly TimeProvider _timeProvider;
  private readonly ILogger<EnrollInstitutionAsMemberCommandHandler> _logger;

  public EnrollInstitutionAsMemberCommandHandler(
    IInstitutionRepository institutions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<EnrollInstitutionAsMemberCommandHandler> logger)
  {
    _institutions = institutions;
    _unitOfWork = unitOfWork;
    _timeProvider = timeProvider;
    _logger = logger;
  }

  public async Task<Result<InstitutionId>> Handle(
    EnrollInstitutionAsMemberCommand command,
    CancellationToken ct)
  {
    using var activity = InstitutionTelemetry.ActivitySource.StartActivity(
      InstitutionTelemetry.Activities.EnrollInstitutionAsMember);

    activity?.SetTag(InstitutionTelemetry.Tags.Operation, "enroll_as_member");

    try
    {
      // 1. Load the institution.
      var institution = await _institutions.GetByIdAsync(command.Id, ct);

      if (institution is null)
      {
        SetResult(activity, InstitutionTelemetry.Results.NotFound);

        return Result.Failure<InstitutionId>(
          InstitutionApplicationErrors.InstitutionShouldExists);
      }

      // 2. Apply the business rule.
      var result = institution.EnrollAsMember(_timeProvider.GetUtcNow());

      if (result.IsFailure)
      {
        SetResult(activity, InstitutionTelemetry.Results.InvalidDomain);

        return Result.Failure<InstitutionId>(result.Error);
      }

      // 3. Persist.
      await _unitOfWork.SaveChangesAsync(ct);

      SetResult(activity, InstitutionTelemetry.Results.Success);

      return Result.Success(institution.Id);
    }
    catch (OperationCanceledException) when (ct.IsCancellationRequested)
    {
      throw;
    }
    catch (DependencyUnavailableException ex)
    {
      SetResult(activity, InstitutionTelemetry.Results.DependencyUnavailable);
      RecordException(activity, ex);

      _logger.LogWarning(
        ex,
        "A dependency was unavailable while enrolling an institution as member.");

      return Result.Failure<InstitutionId>(
        InstitutionApplicationErrors.DependencyUnavailable);
    }
    catch (Exception ex)
    {
      SetResult(activity, InstitutionTelemetry.Results.UnexpectedError);
      RecordException(activity, ex);

      _logger.LogError(
        ex,
        "An unexpected error occurred while enrolling an institution as member.");

      throw;
    }
  }

  // TODO: standardize how to record exceptions accross boundary contexts
  private static void SetResult(Activity? activity, string result) =>
    activity?.SetTag(InstitutionTelemetry.Tags.Result, result);

  private static void RecordException(Activity? activity, Exception exception)
  {
    activity?.AddException(exception);
    activity?.SetStatus(ActivityStatusCode.Error);
  }
}