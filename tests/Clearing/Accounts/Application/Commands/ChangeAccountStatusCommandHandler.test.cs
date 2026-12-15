
using NSubstitute;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Commands;
using OnePlatform.Clearing.Accounts.Application.Errors;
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
            _unitOfWork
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

    [Fact]
    public async Task Handle_WhenAccountDoesNotExist_ReturnsAccountNotFound()
    {
        // Arrange
        var command = new ChangeAccountStatusCommand(
            _accountId,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        _accounts
            .GetByIdAsync(_accountId, Arg.Any<CancellationToken>())
            .Returns((Account?)null);

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.AccountNotFound, result.Error);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenFreezingActiveAccount_ChangesStatusAndPersists()
    {
        // Arrange
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Frozen,
            "Suspicious activity"
        );

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(account.Id, result.Value);
        Assert.Equal(AccountStatus.Frozen, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenUnfreezingFrozenAccount_ChangesStatusAndPersists()
    {
        // Arrange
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

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(account.Id, result.Value);
        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.Received(1)
            .SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenFreezingAlreadyFrozenAccount_ReturnsDomainErrorWithoutSaving()
    {
        // Arrange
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

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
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
        // Arrange
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Active,
            "Activation request"
        );

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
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

    [Fact]
    public async Task Handle_WhenClosingAccount_ReturnsClosureUnavailableWithoutSaving()
    {
        // Arrange
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            AccountStatus.Closed,
            "Customer requested closure"
        );

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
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
        // Arrange
        var account = CreateAccount();

        _accounts
            .GetByIdAsync(account.Id, Arg.Any<CancellationToken>())
            .Returns(account);

        var command = new ChangeAccountStatusCommand(
            account.Id,
            (AccountStatus)999,
            "Unknown status"
        );

        // Act
        var result = await _sut.Handle(command, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountApplicationErrors.InvalidStatus, result.Error);

        Assert.Equal(AccountStatus.Active, account.Status);

        await _unitOfWork.DidNotReceiveWithAnyArgs()
            .SaveChangesAsync(default);
    }

    [Fact]
    public async Task Handle_WhenPersistenceFails_PropagatesException()
    {
        // Arrange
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
            "Database unavailable"
        );

        _unitOfWork
            .SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Handle(command, CancellationToken.None)
        );

        Assert.Same(exception, thrown);

        // The in-memory aggregate was changed, but persistence failed.
        Assert.Equal(AccountStatus.Frozen, account.Status);
    }
}
