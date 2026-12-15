
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Shared.Domain.Tests.ValueObjects;

public sealed class CurrencyTests
{
    // ---------- 1. VALID INPUT ----------

    [Theory]
    [InlineData("USD", "USD", 2)]
    [InlineData("eur", "EUR", 2)]
    [InlineData("cOp", "COP", 2)]
    [InlineData("  GBP  ", "GBP", 2)]
    [InlineData("\tjpy\n", "JPY", 0)]
    [InlineData("kwd", "KWD", 3)]
    public void Create_WithSupportedCode_ReturnsSuccessAndMetadata(
        string input,
        string expectedCode,
        int expectedMinorUnitDigits)
    {
        var result = Currency.Create(input);

        Assert.True(result.IsSuccess);
        Assert.Equal(expectedCode, result.Value.Code);
        Assert.Equal(
            expectedMinorUnitDigits,
            result.Value.MinorUnitDigits);
    }

    // ---------- 2. UNSUPPORTED CURRENCY ----------

    [Theory]
    [InlineData("ZZZ")]
    [InlineData("XYZ")]
    [InlineData("ABC")]
    public void Create_WithUnknownButWellFormedCode_ReturnsUnsupportedCurrencyFailure(
        string input)
    {
        var result = Currency.Create(input);

        Assert.True(result.IsFailure);
        Assert.Equal(
            CurrencyErrors.UnsupportedCurrency,
            result.Error);
    }

    // ---------- 3. INVALID INPUT ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithNullOrBlank_ReturnsInvalidCodeFailure(
        string? input)
    {
        var result = Currency.Create(input!);

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.InvalidCode, result.Error);
    }

    [Theory]
    [InlineData("U")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("US D")]
    [InlineData(" US ")]
    public void Create_WithWrongLength_ReturnsInvalidCodeFailure(
        string input)
    {
        var result = Currency.Create(input);

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.InvalidCode, result.Error);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("US1")]
    [InlineData("U$D")]
    [InlineData("U D")]
    [InlineData("U-D")]
    [InlineData("ÉUR")]
    [InlineData("éur")]
    public void Create_WithNonAsciiLetters_ReturnsInvalidCodeFailure(
        string input)
    {
        var result = Currency.Create(input);

        Assert.True(result.IsFailure);
        Assert.Equal(CurrencyErrors.InvalidCode, result.Error);
    }

    // ---------- 4. EQUALITY ----------

    [Fact]
    public void Create_WithSameCodeInDifferentFormats_ProducesEqualCurrencies()
    {
        var first = Currency.Create("usd").Value;
        var second = Currency.Create("  USD ").Value;

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Create_WithDifferentCodes_ProducesDifferentCurrencies()
    {
        var usd = Currency.Create("USD").Value;
        var eur = Currency.Create("EUR").Value;

        Assert.NotEqual(usd, eur);
    }

    // ---------- 5. ERROR DEFINITIONS ----------

    [Fact]
    public void InvalidCodeError_HasExpectedCodeAndMessage()
    {
        Assert.Equal(
            "CurrencyErrors.InvalidCode",
            CurrencyErrors.InvalidCode.Code);

        Assert.Equal(
            "Currency must be a 3-letter ISO code, for example USD.",
            CurrencyErrors.InvalidCode.Message);
    }

    [Fact]
    public void UnsupportedCurrencyError_HasExpectedCodeAndMessage()
    {
        Assert.Equal(
            "Currency.Unsupported",
            CurrencyErrors.UnsupportedCurrency.Code);

        Assert.Equal(
            "The specified currency is not supported.",
            CurrencyErrors.UnsupportedCurrency.Message);
    }
}
