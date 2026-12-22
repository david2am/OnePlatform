using System.Diagnostics;
using Microsoft.Extensions.Logging;

using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Persistence;
using OnePlatform.Clearing.Accounts.Application.Telemetry;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;

using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Commands;

public sealed class OpenAccountCommandHandler
    : ICommandHandler<OpenAccountCommand, AccountId>
{
    private readonly IAccountRepository _accounts;
    private readonly IInstitutionEligibilityProvider _institutionEligibility;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<OpenAccountCommandHandler> _logger;

    public OpenAccountCommandHandler(
        IAccountRepository accountRepository,
        IInstitutionEligibilityProvider institutionEligibility,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider,
        ILogger<OpenAccountCommandHandler> logger)
    {
        _accounts = accountRepository;
        _institutionEligibility = institutionEligibility;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<Result<AccountId>> Handle(
        OpenAccountCommand command,
        CancellationToken ct)
    {
        using var activity = AccountTelemetry.ActivitySource
            .StartActivity(AccountTelemetry.Activities.OpenAccount);

        activity?.SetTag(AccountTelemetry.Tags.Operation, "open");

        try
        {
            return await HandleCoreAsync(command, activity, ct);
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
                "A dependency required to open the account is unavailable.");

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
                "Unexpected error opening account.");

            throw;
        }
    }

    private async Task<Result<AccountId>> HandleCoreAsync(
        OpenAccountCommand command,
        Activity? activity,
        CancellationToken ct)
    {
        // 1. Check institution eligibility.
        var eligibility = await _institutionEligibility.GetEligibilityAsync(
            command.InstitutionId,
            ct);

        switch (eligibility)
        {
            case InstitutionEligibility.NotFound:
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.NotFound);

                return Result.Failure<AccountId>(
                    AccountApplicationErrors.InstitutionNotFound);

            case InstitutionEligibility.NotEligible:
                activity?.SetTag(
                    AccountTelemetry.Tags.Result,
                    AccountTelemetry.Results.ValidationFailed);

                return Result.Failure<AccountId>(
                    AccountApplicationErrors.InstitutionNotEligible);

            case InstitutionEligibility.Eligible:
                break;

            default:
                throw new ArgumentOutOfRangeException(
                    nameof(eligibility),
                    eligibility,
                    null);
        }

        // 2. Check account uniqueness.
        var exists = await _accounts.ExistsAsync(
            command.InstitutionId,
            command.Currency,
            ct);

        if (exists)
        {
            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.Duplicate);

            activity?.SetTag(
                AccountTelemetry.Tags.DuplicateSource,
                AccountTelemetry.DuplicateSources.PreCheck);

            return Result.Failure<AccountId>(
                AccountApplicationErrors.AccountAlreadyExists);
        }

        // 3. Create account.
        var now = _timeProvider.GetUtcNow();

        var result = Account.Open(
            command.InstitutionId,
            command.Currency,
            now);

        if (result.IsFailure)
        {
            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.InvalidDomain);

            return Result.Failure<AccountId>(result.Error);
        }

        var account = result.Value;

        // 4. Persist.
        await _accounts.AddAsync(account, ct);

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (PersistenceConflictException ex)
            when (ex.ConstraintName ==
                  AccountPersistenceConstraints.UniqueInstitutionCurrency)
        {
            activity?.SetTag(
                AccountTelemetry.Tags.Result,
                AccountTelemetry.Results.Duplicate);

            activity?.SetTag(
                AccountTelemetry.Tags.DuplicateSource,
                AccountTelemetry.DuplicateSources.UniqueConstraint);

            return Result.Failure<AccountId>(
                AccountApplicationErrors.AccountAlreadyExists);
        }

        activity?.SetTag(
            AccountTelemetry.Tags.Result,
            AccountTelemetry.Results.Success);

        return Result.Success(account.Id);
    }
}