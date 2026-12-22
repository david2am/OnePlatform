using System.Diagnostics;
using OnePlatform.Clearing.Institutions.Application.Errors;
using OnePlatform.Clearing.Institutions.Application.Exceptions;
using OnePlatform.Clearing.Institutions.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Queries;

public sealed class GetInstitutionByRoutingNumberQueryHandler
    : IQueryHandler<GetInstitutionByRoutingNumberQuery, InstitutionResponse>
{
    private readonly IInstitutionRepository _institutions;

    public GetInstitutionByRoutingNumberQueryHandler(
        IInstitutionRepository institutions)
    {
        _institutions = institutions;
    }

    public async Task<Result<InstitutionResponse>> Handle(
        GetInstitutionByRoutingNumberQuery request,
        CancellationToken ct)
    {
        using var activity = InstitutionTelemetry.ActivitySource.StartActivity(
            InstitutionTelemetry.Activities.GetInstitutionByRoutingNumber,
            ActivityKind.Internal);

        activity?.SetTag(
            InstitutionTelemetry.Tags.Operation,
            InstitutionTelemetry.Activities.GetInstitutionByRoutingNumber);

        var routingNumberResult = RoutingNumber.Create(request.RoutingNumber);

        if (routingNumberResult.IsFailure)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.InvalidDomain);

            return Result.Failure<InstitutionResponse>(
                routingNumberResult.Error);
        }

        try
        {
            var institution = await _institutions.GetByRoutingNumberAsync(
                routingNumberResult.Value,
                ct);

            if (institution is null)
            {
                activity?.SetTag(
                    InstitutionTelemetry.Tags.Result,
                    InstitutionTelemetry.Results.NotFound);

                return Result.Failure<InstitutionResponse>(
                    InstitutionApplicationErrors.InstitutionNotFound(
                        request.RoutingNumber));
            }

            var response = new InstitutionResponse(
                institution.Name,
                institution.RoutingNumber,
                institution.IsMember,
                institution.MembershipSince);

            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.Success);

            activity?.SetTag(
                InstitutionTelemetry.Tags.IsMember,
                institution.IsMember);

            return Result.Success(response);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Cancellation is intentional and must propagate.
            throw;
        }
        catch (InstitutionDependencyUnavailableException)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.DependencyUnavailable);

            activity?.SetStatus(
                ActivityStatusCode.Error,
                "Institution repository unavailable");

            return Result.Failure<InstitutionResponse>(
                InstitutionApplicationErrors.DependencyUnavailable);
        }
        catch (Exception ex)
        {
            activity?.SetTag(
                InstitutionTelemetry.Tags.Result,
                InstitutionTelemetry.Results.UnexpectedError);

            activity?.SetStatus(
                ActivityStatusCode.Error,
                ex.GetType().Name);

            return Result.Failure<InstitutionResponse>(
                InstitutionApplicationErrors.UnexpectedError);
        }
    }
}