
using Microsoft.Extensions.Logging;

using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Telemetry;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Queries;

public sealed class GetAccountsByInstitutionIdQueryHandler
    : IQueryHandler<
        GetAccountsByInstitutionIdQuery,
        IReadOnlyList<AccountResponse>>
{
    private readonly IAccountRepository _accounts;
    private readonly ILogger<GetAccountsByInstitutionIdQueryHandler> _logger;

    public GetAccountsByInstitutionIdQueryHandler(
        IAccountRepository accounts,
        ILogger<GetAccountsByInstitutionIdQueryHandler> logger
    )
    {
        _accounts = accounts;
        _logger = logger;
    }

    public async Task<Result<IReadOnlyList<AccountResponse>>> Handle(
        GetAccountsByInstitutionIdQuery request,
        CancellationToken ct
    )
    {
        using var activity = AccountTelemetry.ActivitySource.StartActivity(
            AccountTelemetry.Activities.GetAccountsByInstitutionId);

        activity?.SetTag(
            AccountTelemetry.Tags.Operation,
            "get_by_institution_id");

        try
        {
            // 1. Validate institution ID.
            var institutionIdResult = InstitutionId.Create(
                request.InstitutionId);

            if (institutionIdResult.IsFailure)
            {
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.InvalidId);

                return Result.Failure<IReadOnlyList<AccountResponse>>(
                    institutionIdResult.Error);
            }

            // 2. Retrieve accounts.
            var accounts = await _accounts.GetByInstitutionIdAsync(
                institutionIdResult.Value,
                ct);

            // 3. Map to response DTOs.
            var response = accounts
                .Select(a => new AccountResponse(
                    a.Id,
                    a.InstitutionId,
                    a.Currency,
                    a.Status,
                    a.OpenedAt))
                .ToList();

            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.Success);

            activity?.SetTag(
                AccountTelemetry.Tags.AccountsCount,
                response.Count);

            return Result.Success<IReadOnlyList<AccountResponse>>(response);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (AccountDependencyUnavailableException ex)
        {
            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.DependencyUnavailable);

            ActivityException.RecordException(activity, ex);

            _logger.LogWarning(
                ex,
                "A dependency was unavailable while retrieving accounts for institution {InstitutionId}.",
                request.InstitutionId);

            return Result.Failure<IReadOnlyList<AccountResponse>>(
                AccountApplicationErrors.DependencyUnavailable);
        }
        catch (Exception ex)
        {
            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.UnexpectedError);

            ActivityException.RecordException(activity, ex);

            _logger.LogError(
                ex,
                "Unexpected error while retrieving accounts for institution {InstitutionId}.",
                request.InstitutionId);

            throw;
        }
    }
}
