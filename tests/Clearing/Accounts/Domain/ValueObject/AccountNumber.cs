
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using Xunit;

namespace OnePlatform.Clearing.Tests.Accounts.Domain.ValueObjects;

public sealed class AccountNumberTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Create_WhenValueIsNullOrWhitespace_ReturnsRequiredError(
        string? value)
    {
        // Act
        var result = AccountNumber.Create(value);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountNumberErrors.Required, result.Error);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("123456")]
    [InlineData("1234567890123456")]
    [InlineData("12345678901234567")]
    public void Create_WhenValueContainsOneToSeventeenAsciiDigits_ReturnsSuccess(
        string value)
    {
        // Act
        var result = AccountNumber.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void Create_WhenValueExceedsMaximumLength_ReturnsInvalidError()
    {
        // Arrange
        var value = "123456789012345678";

        // Act
        var result = AccountNumber.Create(value);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountNumberErrors.Invalid, result.Error);
    }

    [Theory]
    [InlineData("123ABC")]
    [InlineData("ABC123")]
    [InlineData("123-456")]
    [InlineData("123 456")]
    [InlineData("123.456")]
    [InlineData("+123")]
    [InlineData("-123")]
    [InlineData("１２３")]
    [InlineData("١٢٣")]
    public void Create_WhenValueContainsNonAsciiDigits_ReturnsInvalidError(
        string value)
    {
        // Act
        var result = AccountNumber.Create(value);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountNumberErrors.Invalid, result.Error);
    }

    [Fact]
    public void Create_WhenValueContainsLeadingZeros_PreservesOriginalValue()
    {
        // Arrange
        var value = "000012345";

        // Act
        var result = AccountNumber.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }
}
