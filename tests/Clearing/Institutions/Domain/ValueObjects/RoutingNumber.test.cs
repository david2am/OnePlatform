
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Institutions.Domain.ValueObjects;

public sealed class RoutingNumberTests
{
  [Fact]
  public void Create_ShouldReturnFailure_WhenValueIsNull()
  {
      // Arrange
      string value = null!;

      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsFailure);
      Assert.Equal(RoutingNumberErrors.Required, result.Error);
  }

  [Theory]
  [InlineData("")]
  [InlineData(" ")]
  [InlineData("   ")]
  public void Create_ShouldReturnFailure_WhenValueIsEmptyOrWhitespace(string value)
  {
      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsFailure);
      Assert.Equal(RoutingNumberErrors.Required, result.Error);
  }

  [Theory]
  [InlineData("12345678")]
  [InlineData("1234567890")]
  public void Create_ShouldReturnFailure_WhenLengthIsInvalid(string value)
  {
      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsFailure);
      Assert.Equal(RoutingNumberErrors.Invalid, result.Error);
  }

  [Theory]
  [InlineData("12345678A")]
  [InlineData("12345A789")]
  [InlineData("123-56789")]
  [InlineData("123 56789")]
  public void Create_ShouldReturnFailure_WhenValueContainsNonDigits(string value)
  {
      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsFailure);
      Assert.Equal(RoutingNumberErrors.Invalid, result.Error);
  }

  [Theory]
  [InlineData("123456789")]
  [InlineData("021000020")]
  public void Create_ShouldReturnFailure_WhenChecksumIsInvalid(string value)
  {
      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsFailure);
      Assert.Equal(RoutingNumberErrors.Invalid, result.Error);
  }

  [Theory]
  [InlineData("021000021")]
  [InlineData("123456780")]
  public void Create_ShouldReturnSuccess_WhenRoutingNumberIsValid(string value)
  {
      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsSuccess);
      Assert.Equal(value, result.Value.Value);
  }

  [Fact]
  public void Create_ShouldTrimValue_WhenRoutingNumberContainsSurroundingWhitespace()
  {
      // Arrange
      var value = " 021000021 ";

      // Act
      var result = RoutingNumber.Create(value);

      // Assert
      Assert.True(result.IsSuccess);
      Assert.Equal("021000021", result.Value.Value);
  }

  [Fact]
  public void Equals_ShouldReturnTrue_WhenRoutingNumbersHaveSameValue()
  {
      // Arrange
      var first = RoutingNumber.Create("021000021").Value;
      var second = RoutingNumber.Create("021000021").Value;

      // Assert
      Assert.Equal(first, second);
  }

  [Fact]
  public void Equals_ShouldReturnFalse_WhenRoutingNumbersHaveDifferentValues()
  {
      // Arrange
      var first = RoutingNumber.Create("021000021").Value;
      var second = RoutingNumber.Create("123456780").Value;

      // Assert
      Assert.NotEqual(first, second);
  }

  [Theory]
  [InlineData("021000021")] // Valid
  [InlineData("021000020")] // Invalid
  [InlineData("123456780")] // Valid
  [InlineData("123456789")] // Invalid
  [InlineData("111000025")] // Valid
  public void Create_ShouldValidateAbaChecksum(string value)
  {
    // Act
    var result = RoutingNumber.Create(value);

    // Assert
    if (value is "021000021" or "123456780" or "111000025")
        Assert.True(result.IsSuccess);
    else
        Assert.Equal(RoutingNumberErrors.Invalid, result.Error);
  }
}
