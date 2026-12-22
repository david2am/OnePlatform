using Microsoft.Extensions.Logging;

using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Telemetry;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class ChangeAccountStatusCommandHandler
    : ICommandHandler<ChangeAccountStatusCommand, AccountId>
{
    private readonly IAccountRepository _accounts;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ChangeAccountStatusCommandHandler> _logger;

    public ChangeAccountStatusCommandHandler(
        IAccountRepository accountRepository,
        IUnitOfWork unitOfWork,
        ILogger<ChangeAccountStatusCommandHandler> logger
    )
    {
        _accounts = accountRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<AccountId>> Handle(
        ChangeAccountStatusCommand command,
        CancellationToken ct
    )
    {
        using var activity = AccountTelemetry.ActivitySource.StartActivity(
            AccountTelemetry.Activities.ChangeAccountStatus);

        activity?.SetTag(AccountTelemetry.Tags.Operation, "change_status");
        activity?.SetTag(
            AccountTelemetry.Tags.Status,
            command.Status.ToString());

        try
        {
            // 1. Retrieve account.
            var account = await _accounts.GetByIdAsync(
                command.Id,
                ct);

            if (account is null)
            {
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.NotFound);

                return Result.Failure<AccountId>(
                    AccountApplicationErrors.AccountNotFound);
            }

            // 2. Retrieve balance only when closing.
            // TODO: Implement when the ledger is available.
            // Account closure should likely be handled by a dedicated
            // CloseAccountCommandHandler.

            // 3. Execute the requested domain operation.
            var result = command.Status switch
            {
                AccountStatus.Active => account.Unfreeze(command.Reason),

                AccountStatus.Frozen => account.Freeze(command.Reason),

                AccountStatus.Closed => Result.Failure(
                    AccountApplicationErrors.AccountClosureUnavailable),

                _ => Result.Failure(
                    AccountApplicationErrors.InvalidStatus)
            };

            if (result.IsFailure)
            {
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.InvalidDomain);

                return Result.Failure<AccountId>(result.Error);
            }

            // 4. Persist changes.
            await _unitOfWork.SaveChangesAsync(ct);

            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.Success);

            return Result.Success(account.Id);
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
                "A dependency was unavailable while changing account {AccountId} status to {Status}.",
                command.Id,
                command.Status);

            return Result.Failure<AccountId>(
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
                "Unexpected error while changing account {AccountId} status to {Status}.",
                command.Id,
                command.Status);

            throw;
        }
    }
}