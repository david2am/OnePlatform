using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using Xunit;

namespace OnePlatform.Clearing.Payments.Domain.UnitTests.ValueObjects;

public class PartyAccountNumberTests
{
    // ---------- Required ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    [InlineData("\u00A0")]   // non-breaking space is also whitespace
    public void Create_WhenValueIsNullOrWhitespace_ReturnsRequiredError(string? value)
    {
        // "!" is needed only while the parameter is declared as "string".
        // If you change it to "string?" (suggestion 2), remove it.
        var result = PartyAccountNumber.Create(value!);

        Assert.True(result.IsFailure);
        Assert.Equal(PartyAccountNumberErrors.Required, result.Error);
    }

    // ---------- Valid values ----------

    [Theory]
    [InlineData("12345678")]
    [InlineData("ABC123")]
    [InlineData("000123")]   // leading zeros are kept
    [InlineData("12-34")]    // no character restrictions today
    public void Create_WhenValueIsValid_ReturnsSuccessWithSameValue(string value)
    {
        var result = PartyAccountNumber.Create(value);

        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    // ---------- Trimming ----------

    [Theory]
    [InlineData(" 12345", "12345")]
    [InlineData("12345 ", "12345")]
    [InlineData("  12345  ", "12345")]
    [InlineData("\t12345\n", "12345")]
    [InlineData("\u00A012345", "12345")]
    public void Create_WhenValueHasOuterWhitespace_TrimsIt(string input, string expected)
    {
        var result = PartyAccountNumber.Create(input);

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value.Value);
    }

    [Fact]
    public void Create_WhenValueHasInnerWhitespace_KeepsIt()
    {
        var result = PartyAccountNumber.Create("1234 5678");

        Assert.True(result.IsSuccess);
        Assert.Equal("1234 5678", result.Value.Value);
    }

    // ---------- Equality ----------

    [Fact]
    public void TwoPartyAccountNumbers_WithSameValue_AreEqual()
    {
        var first = PartyAccountNumber.Create("12345").Value;
        var second = PartyAccountNumber.Create("12345").Value;

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void TwoPartyAccountNumbers_DifferingOnlyByOuterWhitespace_AreEqual()
    {
        var first = PartyAccountNumber.Create("12345").Value;
        var second = PartyAccountNumber.Create("  12345  ").Value;

        Assert.Equal(first, second);
    }

    [Fact]
    public void TwoPartyAccountNumbers_WithDifferentValues_AreNotEqual()
    {
        var first = PartyAccountNumber.Create("12345").Value;
        var second = PartyAccountNumber.Create("54321").Value;

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TwoPartyAccountNumbers_DifferingOnlyByCase_AreNotEqual()
    {
        // Documents today's behavior: comparison is case-sensitive.
        // If you apply normalization (suggestion 5), change this test.
        var first = PartyAccountNumber.Create("ab123").Value;
        var second = PartyAccountNumber.Create("AB123").Value;

        Assert.NotEqual(first, second);
    }

    // ---------- ToString ----------

    [Fact]
    public void ToString_ReturnsTheValue()
    {
        var accountNumber = PartyAccountNumber.Create("12345").Value;

        Assert.Equal("12345", accountNumber.ToString());
    }
}

public class PartyAccountNumberErrorsTests
{
    [Fact]
    public void Required_HasExpectedCodeAndMessage()
    {
        Assert.Equal("PartyAccountNumber.Required", PartyAccountNumberErrors.Required.Code);
        Assert.Equal("Party account number is required.", PartyAccountNumberErrors.Required.Message);
    }
}