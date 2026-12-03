
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Domain.Entities;

public sealed class AccountTests
{
    private static readonly DateTimeOffset OpenedAt =
        new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    private static InstitutionId CreateInstitutionId() =>
        InstitutionId.New();

    private static Currency CreateCurrency() =>
        Currency.Create("USD").Value;

    private static Account CreateAccount() =>
        Account.Open(
            CreateInstitutionId(),
            CreateCurrency(),
            OpenedAt
        ).Value;

    // Open

    [Fact]
    public void Open_WithValidInput_ShouldCreateActiveAccount()
    {
        var institutionId = CreateInstitutionId();
        var currency = CreateCurrency();

        var result = Account.Open(
            institutionId,
            currency,
            OpenedAt);

        Assert.True(result.IsSuccess);

        var account = result.Value;

        Assert.NotNull(account.Id);
        Assert.Equal(institutionId, account.InstitutionId);
        Assert.Equal(currency, account.Currency);
        Assert.Equal(OpenedAt, account.OpenedAt);
        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Open_WithNullInstitutionId_ShouldFail()
    {
        var result = Account.Open(
            null!,
            CreateCurrency(),
            OpenedAt);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InstitutionRequired,
            result.Error);
    }

    [Fact]
    public void Open_WithNullCurrency_ShouldFail()
    {
        var result = Account.Open(
            CreateInstitutionId(),
            null!,
            OpenedAt);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.CurrencyRequired,
            result.Error);
    }

    [Fact]
    public void Open_WithDefaultOpenedAt_ShouldFail()
    {
        var result = Account.Open(
            CreateInstitutionId(),
            CreateCurrency(),
            default);

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.OpenedAtRequired,
            result.Error);
    }

    // Freeze

    [Fact]
    public void Freeze_WhenActive_ShouldTransitionToFrozen()
    {
        var account = CreateAccount();

        var result = account.Freeze("just because");

        Assert.True(result.IsSuccess);
        Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void Freeze_WhenAlreadyFrozen_ShouldFail()
    {
        var account = CreateAccount();

        account.Freeze("just because");

        var result = account.Freeze("just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Frozen,
                AccountStatus.Frozen),
            result.Error);

        Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void Freeze_WhenClosed_ShouldFail()
    {
        var account = CreateAccount();

        account.Close(0, "just because");

        var result = account.Freeze("just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Closed,
                AccountStatus.Frozen),
            result.Error);

        Assert.Equal(AccountStatus.Closed, account.Status);
    }

    // Unfreeze

    [Fact]
    public void Unfreeze_WhenFrozen_ShouldTransitionToActive()
    {
        var account = CreateAccount();

        account.Freeze("just because");

        var result = account.Unfreeze("just because");

        Assert.True(result.IsSuccess);
        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Unfreeze_WhenActive_ShouldFail()
    {
        var account = CreateAccount();

        var result = account.Unfreeze("just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Active,
                AccountStatus.Active),
            result.Error);

        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Unfreeze_WhenClosed_ShouldFail()
    {
        var account = CreateAccount();

        account.Close(0, "just because");

        var result = account.Unfreeze("just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.InvalidTransition(
                AccountStatus.Closed,
                AccountStatus.Active),
            result.Error);

        Assert.Equal(AccountStatus.Closed, account.Status);
    }

    // Close

    [Fact]
    public void Close_WhenActiveAndBalanceIsZero_ShouldSucceed()
    {
        var account = CreateAccount();

        var result = account.Close(0, "just because");

        Assert.True(result.IsSuccess);
        Assert.Equal(AccountStatus.Closed, account.Status);
    }

    [Fact]
    public void Close_WhenFrozenAndBalanceIsZero_ShouldSucceed()
    {
        var account = CreateAccount();

        account.Freeze("just because");

        var result = account.Close(0, "just because");

        Assert.True(result.IsSuccess);
        Assert.Equal(AccountStatus.Closed, account.Status);
    }

    [Theory]
    [InlineData(100)]
    [InlineData(-100)]
    public void Close_WhenBalanceIsNotZero_ShouldFail(
        long currentBalanceMinor)
    {
        var account = CreateAccount();

        var result = account.Close(currentBalanceMinor, "just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.BalanceNotZero,
            result.Error);

        Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void Close_WhenAlreadyClosed_ShouldFail()
    {
        var account = CreateAccount();

        account.Close(0, "just because");

        var result = account.Close(0, "just because");

        Assert.True(result.IsFailure);
        Assert.Equal(
            AccountErrors.AccountClosed,
            result.Error);

        Assert.Equal(AccountStatus.Closed, account.Status);
    }
}
