
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Shared.Domain.Tests.ValueObjects;

public sealed class MoneyTests
{
    private static Currency CreateCurrency(string code) =>
        Currency.Create(code).Value;

    [Theory]
    [InlineData(1500)]
    [InlineData(0)]
    [InlineData(-1500)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void Create_WithAnyMinorUnitsAndCurrency_ReturnsSuccess(
        long minorUnits)
    {
        var currency = CreateCurrency("USD");

        var result = Money.Create(minorUnits, currency);

        Assert.True(result.IsSuccess);
        Assert.Equal(minorUnits, result.Value.MinorUnits);
        Assert.Equal(currency, result.Value.Currency);
    }

    [Fact]
    public void Create_WithNullCurrency_ReturnsCurrencyRequiredFailure()
    {
        var result = Money.Create(100, null!);

        Assert.True(result.IsFailure);
        Assert.Equal(
            MoneyErrors.CurrencyRequired.Code,
            result.Error.Code);
        Assert.Equal(
            MoneyErrors.CurrencyRequired.Message,
            result.Error.Message);
    }

    [Fact]
    public void ToMajorUnits_WithUsd_ReturnsAmountDividedBy100()
    {
        var money = Money.Create(12575, CreateCurrency("USD")).Value;

        var result = money.ToMajorUnits();

        Assert.Equal(125.75m, result);
    }

    [Fact]
    public void ToMajorUnits_WithJpy_ReturnsUnchangedAmount()
    {
        var money = Money.Create(125, CreateCurrency("JPY")).Value;

        var result = money.ToMajorUnits();

        Assert.Equal(125m, result);
    }

    [Fact]
    public void ToMajorUnits_WithKwd_ReturnsAmountDividedBy1000()
    {
        var money = Money.Create(125750, CreateCurrency("KWD")).Value;

        var result = money.ToMajorUnits();

        Assert.Equal(125.750m, result);
    }

    [Fact]
    public void ToMajorUnits_WithZeroMinorUnits_ReturnsZero()
    {
        var money = Money.Create(0, CreateCurrency("USD")).Value;

        var result = money.ToMajorUnits();

        Assert.Equal(0m, result);
    }

    [Fact]
    public void ToMajorUnits_WithNegativeMinorUnits_ReturnsNegativeAmount()
    {
        var money = Money.Create(-12575, CreateCurrency("USD")).Value;

        var result = money.ToMajorUnits();

        Assert.Equal(-125.75m, result);
    }

    [Fact]
    public void TwoMoneyInstances_WithSameAmountAndCurrency_AreEqual()
    {
        var currencyA = CreateCurrency("USD");
        var currencyB = CreateCurrency("USD");

        var first = Money.Create(2500, currencyA).Value;
        var second = Money.Create(2500, currencyB).Value;

        Assert.Equal(first, second);
    }

    [Fact]
    public void TwoMoneyInstances_WithDifferentAmounts_AreNotEqual()
    {
        var currency = CreateCurrency("USD");

        var first = Money.Create(2500, currency).Value;
        var second = Money.Create(3000, currency).Value;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TwoMoneyInstances_WithDifferentCurrencies_AreNotEqual()
    {
        var first = Money.Create(1000, CreateCurrency("USD")).Value;
        var second = Money.Create(1000, CreateCurrency("EUR")).Value;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void MoneyErrors_HaveExpectedCodesAndMessages()
    {
        Assert.Equal(
            "MoneyErrors.CurrencyRequired",
            MoneyErrors.CurrencyRequired.Code);

        Assert.Equal(
            "Currency type is required.",
            MoneyErrors.CurrencyRequired.Message);
    }
}
