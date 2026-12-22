
using Microsoft.Extensions.Logging;

using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Telemetry;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Queries;

public sealed class GetAccountsByIdQueryHandler
    : IQueryHandler<GetAccountsByIdQuery, AccountResponse>
{
    private readonly IAccountRepository _accounts;
    private readonly ILogger<GetAccountsByIdQueryHandler> _logger;

    public GetAccountsByIdQueryHandler(
        IAccountRepository accounts,
        ILogger<GetAccountsByIdQueryHandler> logger
    )
    {
        _accounts = accounts;
        _logger = logger;
    }

    public async Task<Result<AccountResponse>> Handle(
        GetAccountsByIdQuery request,
        CancellationToken ct
    )
    {
        using var activity = AccountTelemetry.ActivitySource.StartActivity(
            AccountTelemetry.Activities.GetAccountById);

        activity?.SetTag(
            AccountTelemetry.Tags.Operation,
            "get_by_id");

        try
        {
            // 1. Validate account ID.
            var idResult = AccountId.Create(request.Id);

            if (idResult.IsFailure)
            {
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.InvalidId);

                return Result.Failure<AccountResponse>(idResult.Error);
            }

            // 2. Retrieve account.
            var account = await _accounts.GetByIdAsync(
                idResult.Value,
                ct);

            if (account is null)
            {
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.NotFound);

                return Result.Failure<AccountResponse>(
                    AccountApplicationErrors.AccountNotFoundById(request.Id));
            }

            // 3. Map to response DTO.
            var response = new AccountResponse(
                account.Id,
                account.InstitutionId,
                account.Currency,
                account.Status,
                account.OpenedAt);

            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.Success);

            activity?.SetTag(
                AccountTelemetry.Tags.Status,
                account.Status.ToString());

            return Result.Success(response);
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
                "A dependency was unavailable while retrieving account {AccountId}.",
                request.Id);

            return Result.Failure<AccountResponse>(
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
                "Unexpected error while retrieving account {AccountId}.",
                request.Id);

            throw;
        }
    }
}
