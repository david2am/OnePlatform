
using Microsoft.Extensions.Logging;
using NSubstitute;

using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Errors;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Application.Commands;

public sealed class ChangeAccountStatusCommandHandlerTests
{
    private readonly IAccountRepository _accounts =
        Substitute.For<IAccountRepository>();

    private readonly IUnitOfWork _unitOfWork =
        Substitute.For<IUnitOfWork>();

    private readonly ILogger<ChangeAccountStatusCommandHandler> _logger =
        Substitute.For<ILogger<ChangeAccountStatusCommandHandler>>();

    private readonly ChangeAccountStatusCommandHandler _sut;

    private readonly AccountId _accountId =
        AccountId.New();

    private readonly InstitutionId _institutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private readonly Currency _currency =
        Currency.Create("USD").Value;

    public ChangeAccountStatusCommandHandlerTests()
    {
        _sut = new ChangeAccountStatusCommandHandler(
            _accounts,
            _unitOfWork,
            _logger
        );
    }

    private Account CreateAccount()
    {
        return Account.Open(
            _institutionId,
            _currency,
            DateTimeOffset.UtcNow
        ).Value;
    }

    // ---------- ACCOUNT RETRIEVAL ----------

    [Fact]
    public async Task Handle_WhenAccountDoesNotExist_ReturnsAccountNotFound()
    {
        var command = new ChangeAccountStatusCommand(
            _accountId,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        _accounts
            .GetByIdAsync(_accountId, Arg.Any<CancellationToken>())
            .Returns((Account?)null);

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.AccountNotFound, result.Error);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- DEPENDENCY UNAVAILABLE ----------

    [Fact]
    public async Task Handle_WhenAccountRepositoryIsUnavailable_ReturnsDependencyUnavailable()
    {
        var command = new ChangeAccountStatusCommand(
            _accountId,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        var exception = new AccountDependencyUnavailableException(
            "Account repository is unavailable."
        );

        _accounts
            .GetByIdAsync(_accountId, Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<Account?>(exception));

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountApplicationErrors.DependencyUnavailable,
            result.Error
        );

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenPersistenceDependencyIsUnavailable_ReturnsDependencyUnavailable()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        var exception = new AccountDependencyUnavailableException(
            "Database is unavailable."
        );

        _unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<int>(exception));

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountApplicationErrors.DependencyUnavailable,
            result.Error
        );

        // The aggregate was changed in memory, but persistence failed.
        Assert.Equal(AccountStatus.Frozen, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // ---------- FREEZE / UNFREEZE ----------

    [Fact]
    public async Task Handle_WhenFreezingActiveAccount_ChangesStatusAndPersists()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(account.Id, result.Value);
        Assert.Equal(AccountStatus.Frozen, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenUnfreezingFrozenAccount_ChangesStatusAndPersists()
    {
        var account = CreateAccount();
        account.Freeze("Suspicious activity");

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Active,
            "Investigation completed"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(account.Id, result.Value);
        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // ---------- INVALID DOMAIN TRANSITIONS ----------

    [Fact]
    public async Task Handle_WhenFreezingAlreadyFrozenAccount_ReturnsDomainErrorWithoutSaving()
    {
        var account = CreateAccount();
        account.Freeze("Initial freeze");

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Another freeze attempt"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Frozen,
                AccountStatus.Frozen
            ),
            result.Error
        );

        Assert.Equal(AccountStatus.Frozen, account.Status);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenActivatingAlreadyActiveAccount_ReturnsDomainErrorWithoutSaving()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Active,
            "Activation request"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Active,
                AccountStatus.Active
            ),
            result.Error
        );

        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- UNSUPPORTED OPERATIONS ----------

    [Fact]
    public async Task Handle_WhenClosingAccount_ReturnsClosureUnavailableWithoutSaving()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Closed,
            "Customer requested closure"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountApplicationErrors.AccountClosureUnavailable,
            result.Error
        );

        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenStatusIsUnknown_ReturnsInvalidStatusWithoutSaving()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            (AccountStatus)999,
            "Unknown status"
        );

        var result = await _sut.Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.InvalidStatus, result.Error);

        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    // ---------- UNEXPECTED EXCEPTIONS ----------

    [Fact]
    public async Task Handle_WhenAccountRepositoryThrowsUnexpectedException_PropagatesException()
    {
        var command = new ChangeAccountStatusCommand(
            _accountId,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        var exception = new InvalidOperationException(
            "Unexpected account lookup failure."
        );

        _accounts
            .GetByIdAsync(_accountId, Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<Account?>(exception));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Handle(command, CancellationToken.None)
        );

        Assert.Same(exception, thrown);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenPersistenceFails_PropagatesException()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        var exception = new InvalidOperationException(
            "Unexpected persistence failure."
        );

        _unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<int>(exception));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Handle(command, CancellationToken.None)
        );

        Assert.Same(exception, thrown);

        // The in-memory aggregate was changed, but persistence failed.
        Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    // ---------- CANCELLATION ----------

    [Fact]
    public async Task Handle_WhenAccountLookupIsCancelled_PropagatesCancellation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var command = new ChangeAccountStatusCommand(
            _accountId,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        _accounts
            .GetByIdAsync(_accountId, cts.Token)
            .Returns(_ => Task.FromCanceled<Account?>(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.Handle(command, cts.Token)
        );

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenPersistenceIsCancelled_PropagatesCancellation()
    {
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        _unitOfWork
            .SaveChangesAsync(cts.Token)
            .Returns(_ => Task.FromCanceled<int>(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.Handle(command, cts.Token)
        );

        Assert.Equal(AccountStatus.Frozen, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(cts.Token);
    }
}
