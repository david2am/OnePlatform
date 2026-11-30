using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Tests.TestSuiteUtils;

namespace OnePlatform.Clearing.Tests.Accounts.Domain.Entities;

public sealed class AccountTests
{
  // ------------------------------------------------------------------
  // Helpers: the ONLY place you need to adapt to your real value objects.
  // (I don't know how InstitutionId / AccountNumber / Currency are created.)
  // ------------------------------------------------------------------
  // "Now" is a fixed value passed to Open, so tests never depend on the real clock.
  private static readonly DateTimeOffset Now =
    new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

  // A valid opening date: one day in the past.
  private static readonly DateTimeOffset OpenedAt = Now.AddDays(-1);

  // Uses your own FakeTimeProvider (assumed: ctor(DateTimeOffset), GetUtcNow(), Advance(TimeSpan)).
  private static FakeTimeProvider AClock() => new(Now);

  private static InstitutionId AnInstitutionId() => InstitutionId.New();      // adapt
  private static AccountNumber AnAccountNumber() => AccountNumber.Create("12345678901234567").Value; // adapt
  private static Currency ACurrency() => Currency.Create("USD").Value;        // adapt

  private static Account AnActiveAccount()
  {
    var result = Account.Open(
      AnInstitutionId(), AnAccountNumber(), ACurrency(), OpenedAt, Now);

    Assert.True(result.IsSuccess, "Test setup failed: could not open account.");
    return result.Value;
  }

  private static Account AFrozenAccount()
  {
    var account = AnActiveAccount();
    Assert.True(account.Freeze().IsSuccess);
    return account;
  }

  private static Account AClosedAccount()
  {
    var account = AnActiveAccount();
    Assert.True(account.Close(0).IsSuccess);
    return account;
  }

  // ------------------------------------------------------------------
  // Open
  // ------------------------------------------------------------------
  public sealed class Open
  {
    [Fact]
    public void WithValidData_ReturnsActiveAccountWithGivenValues()
    {
      var institutionId = AnInstitutionId();
      var accountNumber = AnAccountNumber();
      var currency = ACurrency();

      var result = Account.Open(institutionId, accountNumber, currency, OpenedAt, Now);

      Assert.True(result.IsSuccess);
      var account = result.Value;
      Assert.Equal(institutionId, account.InstitutionId);
      Assert.Equal(accountNumber, account.AccountNumber);
      Assert.Equal(currency, account.Currency);
      Assert.Equal(OpenedAt, account.OpenedAt);
      Assert.Equal(AccountStatus.Active, account.Status);
      Assert.NotNull(account.Id);
    }

    [Fact]
    public void CalledTwice_GeneratesDifferentIds()
    {
      var first = AnActiveAccount();
      var second = AnActiveAccount();

      Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void WithNullInstitution_FailsWithInstitutionRequired()
    {
      var result = Account.Open(null!, AnAccountNumber(), ACurrency(), OpenedAt, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.InstitutionRequired, result.Error);
    }

    [Fact]
    public void WithNullAccountNumber_FailsWithRequiredAccountNumber()
    {
      var result = Account.Open(AnInstitutionId(), null!, ACurrency(), OpenedAt, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.RequiredAccountNumber, result.Error);
    }

    [Fact]
    public void WithNullCurrency_FailsWithCurrencyRequired()
    {
      var result = Account.Open(AnInstitutionId(), AnAccountNumber(), null!, OpenedAt, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.CurrencyRequired, result.Error);
    }

    [Fact]
    public void WithEverythingNull_ReportsInstitutionErrorFirst()
    {
      // Documents the order of the guard clauses.
      var result = Account.Open(null!, null!, null!, OpenedAt, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.InstitutionRequired, result.Error);
    }

    [Fact]
    public void WithDefaultOpenedAt_FailsWithOpenedAtRequired()
    {
      var result = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(), default, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.OpenedAtRequired, result.Error);
    }

    [Fact]
    public void WithDefaultOpenedAtAndNullCurrency_ReportsCurrencyErrorFirst()
    {
      // Documents the guard order: currency is checked before the date.
      var result = Account.Open(
        AnInstitutionId(), AnAccountNumber(), null!, default, Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.CurrencyRequired, result.Error);
    }

    [Fact]
    public void WithOpenedAtEqualToNow_Succeeds()
    {
      // Boundary: "now" itself is allowed (the rule is openedAt > now).
      var result = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(), Now, Now);

      Assert.True(result.IsSuccess);
    }

    [Fact]
    public void WithOpenedAtOneTickAfterNow_FailsWithOpenedAtInFuture()
    {
      // Boundary: the smallest possible step into the future is rejected.
      var result = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(),
        Now.AddTicks(1), Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.OpenedAtInFuture, result.Error);
    }

    [Fact]
    public void WithOpenedAtFarInFuture_FailsWithOpenedAtInFuture()
    {
      var result = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(),
        Now.AddYears(1), Now);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.OpenedAtInFuture, result.Error);
    }

    [Fact]
    public void WhenTimePasses_AFormerlyFutureDateBecomesValid()
    {
      // "now" moves forward between the two calls; the same openedAt flips
      // from "in the future" to "valid".
      var clock = AClock();
      var oneHourAhead = Now.AddHours(1);

      var before = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(),
        oneHourAhead, clock.GetUtcNow());

      clock.Advance(TimeSpan.FromHours(1));

      var after = Account.Open(
        AnInstitutionId(), AnAccountNumber(), ACurrency(),
        oneHourAhead, clock.GetUtcNow());

      Assert.True(before.IsFailure);
      Assert.Equal(AccountErrors.OpenedAtInFuture, before.Error);
      Assert.True(after.IsSuccess);
    }
  }

  // ------------------------------------------------------------------
  // Freeze
  // ------------------------------------------------------------------
  public sealed class Freeze
  {
    [Fact]
    public void OnActiveAccount_Succeeds_AndStatusBecomesFrozen()
    {
      var account = AnActiveAccount();

      var result = account.Freeze();

      Assert.True(result.IsSuccess);
      Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void OnFrozenAccount_FailsWithAlreadyFrozen_AndStatusUnchanged()
    {
      var account = AFrozenAccount();

      var result = account.Freeze();

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.AlreadyFrozen, result.Error);
      Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void OnClosedAccount_FailsWithAccountClosed_AndStatusUnchanged()
    {
      var account = AClosedAccount();

      var result = account.Freeze();

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.AccountClosed, result.Error);
      Assert.Equal(AccountStatus.Closed, account.Status);
    }
  }

  // ------------------------------------------------------------------
  // Unfreeze
  // ------------------------------------------------------------------
  public sealed class Unfreeze
  {
    [Fact]
    public void OnFrozenAccount_Succeeds_AndStatusBecomesActive()
    {
      var account = AFrozenAccount();

      var result = account.Unfreeze();

      Assert.True(result.IsSuccess);
      Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void OnActiveAccount_FailsWithNotFrozen_AndStatusUnchanged()
    {
      var account = AnActiveAccount();

      var result = account.Unfreeze();

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.NotFrozen, result.Error);
      Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void OnClosedAccount_FailsWithAccountClosed_AndStatusUnchanged()
    {
      var account = AClosedAccount();

      var result = account.Unfreeze();

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.AccountClosed, result.Error);
      Assert.Equal(AccountStatus.Closed, account.Status);
    }
  }

  // ------------------------------------------------------------------
  // Close
  // ------------------------------------------------------------------
  public sealed class Close
  {
    [Fact]
    public void OnActiveAccountWithZeroBalance_Succeeds_AndStatusBecomesClosed()
    {
      var account = AnActiveAccount();

      var result = account.Close(0);

      Assert.True(result.IsSuccess);
      Assert.Equal(AccountStatus.Closed, account.Status);
    }

    [Fact]
    public void OnFrozenAccountWithZeroBalance_Succeeds()
    {
      // Documents current behavior: a frozen account CAN be closed.
      var account = AFrozenAccount();

      var result = account.Close(0);

      Assert.True(result.IsSuccess);
      Assert.Equal(AccountStatus.Closed, account.Status);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(long.MaxValue)]
    [InlineData(long.MinValue)]
    public void WithNonZeroBalance_FailsWithBalanceNotZero_AndStatusUnchanged(
      long balanceMinor)
    {
      var account = AnActiveAccount();

      var result = account.Close(balanceMinor);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.BalanceNotZero, result.Error);
      Assert.Equal(AccountStatus.Active, account.Status);
    }

    [Fact]
    public void OnClosedAccount_FailsWithAccountClosed()
    {
      var account = AClosedAccount();

      var result = account.Close(0);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.AccountClosed, result.Error);
    }

    [Fact]
    public void OnClosedAccountWithNonZeroBalance_ReportsAccountClosedFirst()
    {
      // Documents the order of the checks: "closed" wins over "balance".
      var account = AClosedAccount();

      var result = account.Close(500);

      Assert.True(result.IsFailure);
      Assert.Equal(AccountErrors.AccountClosed, result.Error);
    }
  }

  // ------------------------------------------------------------------
  // Lifecycle: several operations in a row
  // ------------------------------------------------------------------
  public sealed class Lifecycle
  {
    [Fact]
    public void FreezeUnfreezeFreeze_Works()
    {
      var account = AnActiveAccount();

      Assert.True(account.Freeze().IsSuccess);
      Assert.True(account.Unfreeze().IsSuccess);
      Assert.True(account.Freeze().IsSuccess);

      Assert.Equal(AccountStatus.Frozen, account.Status);
    }

    [Fact]
    public void ClosedIsTerminal_NoOperationCanReopenIt()
    {
      var account = AClosedAccount();

      Assert.True(account.Freeze().IsFailure);
      Assert.True(account.Unfreeze().IsFailure);
      Assert.True(account.Close(0).IsFailure);

      Assert.Equal(AccountStatus.Closed, account.Status);
    }
  }
}