
using NSubstitute;

using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Integrations.Payments;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Integrations.Payments;

public class AccountEligibilityAdapterTests
{
    private readonly IAccountRepository _accounts;
    private readonly AccountEligibilityAdapter _sut;

    public AccountEligibilityAdapterTests()
    {
        _accounts = Substitute.For<IAccountRepository>();
        _sut = new AccountEligibilityAdapter(_accounts);
    }

    // ---------- ACTIVE ACCOUNT ----------

    [Fact]
    public async Task IsEligibleAsync_WhenAccountIsActive_ShouldReturnTrue()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var currency = Currency.Create("USD").Value;

        using var cts = new CancellationTokenSource();

        _accounts.GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        ).Returns(Task.FromResult<AccountStatus?>(AccountStatus.Active));

        // Act
        var result = await _sut.IsEligibleAsync(
            institutionId,
            currency,
            cts.Token
        );

        // Assert
        Assert.True(result);

        await _accounts.Received(1).GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        );
    }

    // ---------- FROZEN ACCOUNT ----------

    [Fact]
    public async Task IsEligibleAsync_WhenAccountIsFrozen_ShouldReturnFalse()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var currency = Currency.Create("USD").Value;

        using var cts = new CancellationTokenSource();

        _accounts.GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        ).Returns(Task.FromResult<AccountStatus?>(AccountStatus.Frozen));

        // Act
        var result = await _sut.IsEligibleAsync(
            institutionId,
            currency,
            cts.Token
        );

        // Assert
        Assert.False(result);

        await _accounts.Received(1).GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        );
    }

    // ---------- CLOSED ACCOUNT ----------

    [Fact]
    public async Task IsEligibleAsync_WhenAccountIsClosed_ShouldReturnFalse()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var currency = Currency.Create("USD").Value;

        using var cts = new CancellationTokenSource();

        _accounts.GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        ).Returns(Task.FromResult<AccountStatus?>(AccountStatus.Closed));

        // Act
        var result = await _sut.IsEligibleAsync(
            institutionId,
            currency,
            cts.Token
        );

        // Assert
        Assert.False(result);

        await _accounts.Received(1).GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        );
    }

    // ---------- ACCOUNT DOES NOT EXIST ----------

    [Fact]
    public async Task IsEligibleAsync_WhenAccountDoesNotExist_ShouldReturnFalse()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var currency = Currency.Create("USD").Value;

        using var cts = new CancellationTokenSource();

        _accounts.GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        ).Returns(Task.FromResult<AccountStatus?>(null));

        // Act
        var result = await _sut.IsEligibleAsync(
            institutionId,
            currency,
            cts.Token
        );

        // Assert
        Assert.False(result);

        await _accounts.Received(1).GetStatusAsync(
            institutionId,
            currency,
            cts.Token
        );
    }

    // ---------- EXCEPTION PROPAGATION ----------

    [Fact]
    public async Task IsEligibleAsync_WhenRepositoryThrows_ShouldPropagateException()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var currency = Currency.Create("USD").Value;

        var exception = new InvalidOperationException(
            "Account lookup failed."
        );

        _accounts.GetStatusAsync(
            institutionId,
            currency,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<AccountStatus?>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.IsEligibleAsync(
                institutionId,
                currency,
                CancellationToken.None
            )
        );

        Assert.Same(exception, thrown);

        await _accounts.Received(1).GetStatusAsync(
            institutionId,
            currency,
            CancellationToken.None
        );
    }
}
