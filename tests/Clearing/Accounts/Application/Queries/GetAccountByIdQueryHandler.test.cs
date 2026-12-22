using Microsoft.Extensions.Logging;
using NSubstitute;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Application.Queries;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Application.Queries;

public sealed class GetAccountsByIdQueryHandlerTests
{
    private readonly IAccountRepository _accounts =
        Substitute.For<IAccountRepository>();

    private readonly ILogger<GetAccountsByIdQueryHandler> _logger =
        Substitute.For<ILogger<GetAccountsByIdQueryHandler>>();

    private readonly GetAccountsByIdQueryHandler _sut;

    private readonly InstitutionId _institutionId =
        InstitutionId.FromGuid(Guid.NewGuid());

    private readonly Currency _currency =
        Currency.Create("USD").Value;

    public GetAccountsByIdQueryHandlerTests()
    {
        _sut = new GetAccountsByIdQueryHandler(_accounts, _logger);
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
    public async Task Handle_WhenIdIsEmpty_ReturnsValidationError()
    {
        // Arrange
        var query = new GetAccountsByIdQuery(Guid.Empty);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountIdErrors.Required, result.Error);

        await _accounts.DidNotReceive()
            .GetByIdAsync(
                Arg.Any<AccountId>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handle_WhenAccountDoesNotExist_ReturnsNotFoundError()
    {
        // Arrange
        var accountId = AccountId.New();
        var query = new GetAccountsByIdQuery(accountId.Value);

        _accounts.GetByIdAsync(
            accountId,
            Arg.Any<CancellationToken>()
        ).Returns((Account?)null);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal("Account.NotFound", result.Error.Code);

        await _accounts.Received(1)
            .GetByIdAsync(accountId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenAccountExists_ReturnsMappedResponse()
    {
        // Arrange
        var openedAt = new DateTimeOffset(
            2026, 12, 14, 10, 30, 0, TimeSpan.Zero
        );

        var account = Account.Open(
            _institutionId,
            _currency,
            openedAt
        ).Value;

        var query = new GetAccountsByIdQuery(account.Id.Value);

        _accounts.GetByIdAsync(
            account.Id,
            Arg.Any<CancellationToken>()
        ).Returns(account);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        var response = result.Value;

        Assert.Equal(account.Id, response.Id);
        Assert.Equal(account.InstitutionId, response.InstitutionId);
        Assert.Equal(account.Currency, response.Currency);
        Assert.Equal(account.Status, response.Status);
        Assert.Equal(openedAt, response.OpenedAt);
    }

    [Fact]
    public async Task Handle_WhenAccountIsFrozen_ReturnsFrozenStatus()
    {
        // Arrange
        var account = CreateAccount();
        account.Freeze("Account under review");

        var query = new GetAccountsByIdQuery(account.Id.Value);

        _accounts.GetByIdAsync(
            account.Id,
            Arg.Any<CancellationToken>()
        ).Returns(account);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(AccountStatus.Frozen, result.Value.Status);
    }

    [Fact]
    public async Task Handle_WhenDependencyIsUnavailable_ReturnsDependencyUnavailableError()
    {
        // Arrange
        var accountId = AccountId.New();
        var query = new GetAccountsByIdQuery(accountId.Value);

        var exception = new AccountDependencyUnavailableException(
            "The account repository is unavailable."
        );

        _accounts.GetByIdAsync(
            accountId,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<Account?>(exception));

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            "Account.DependencyUnavailable",
            result.Error.Code
        );

        await _accounts.Received(1)
            .GetByIdAsync(accountId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenUnexpectedExceptionOccurs_RethrowsException()
    {
        // Arrange
        var accountId = AccountId.New();
        var query = new GetAccountsByIdQuery(accountId.Value);

        var exception = new InvalidOperationException(
            "Unexpected repository failure."
        );

        _accounts.GetByIdAsync(
            accountId,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<Account?>(exception));

        // Act
        var actualException = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.Handle(query, CancellationToken.None)
        );

        // Assert
        Assert.Same(exception, actualException);
    }

    [Fact]
    public async Task Handle_WhenOperationIsCancelled_PropagatesCancellation()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var accountId = AccountId.New();
        var query = new GetAccountsByIdQuery(accountId.Value);

        _accounts.GetByIdAsync(
            accountId,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromCanceled<Account?>(cts.Token));

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.Handle(query, cts.Token)
        );

        // Assert
        await _accounts.Received(1)
            .GetByIdAsync(accountId, cts.Token);
    }
}