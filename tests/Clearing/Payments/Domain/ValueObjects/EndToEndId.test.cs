
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Domain.ValueObjects;

public sealed class EndToEndIdTests
{
    [Fact]
    public void Create_WithValidValue_ShouldReturnSuccess()
    {
        // Arrange
        const string value = "E2E-123456";

        // Act
        var result = EndToEndId.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Create_WithNullOrWhitespace_ShouldReturnRequiredError(string? value)
    {
        // Act
        var result = EndToEndId.Create(value!);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(EndToEndIdErrors.Required, result.Error);
    }

    [Fact]
    public void Create_WithExactlyMaxLength_ShouldReturnSuccess()
    {
        // Arrange
        var value = new string('A', EndToEndId.MaxLength);

        // Act
        var result = EndToEndId.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
        Assert.Equal(EndToEndId.MaxLength, result.Value.Value.Length);
    }

    [Fact]
    public void Create_WithValueExceedingMaxLength_ShouldReturnTooLongError()
    {
        // Arrange
        var value = new string('A', EndToEndId.MaxLength + 1);

        // Act
        var result = EndToEndId.Create(value);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(EndToEndIdErrors.TooLong, result.Error);
    }

    [Fact]
    public void Create_WithSingleCharacter_ShouldReturnSuccess()
    {
        // Arrange
        const string value = "A";

        // Act
        var result = EndToEndId.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void ToString_ShouldReturnValue()
    {
        // Arrange
        const string value = "E2E-123456";
        var endToEndId = EndToEndId.Create(value).Value;

        // Act
        var result = endToEndId.ToString();

        // Assert
        Assert.Equal(value, result);
    }

    [Fact]
    public void Equals_WithSameValue_ShouldReturnTrue()
    {
        // Arrange
        const string value = "E2E-123456";

        var first = EndToEndId.Create(value).Value;
        var second = EndToEndId.Create(value).Value;

        // Act & Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Equals_WithDifferentValues_ShouldReturnFalse()
    {
        // Arrange
        var first = EndToEndId.Create("E2E-123456").Value;
        var second = EndToEndId.Create("E2E-654321").Value;

        // Act & Assert
        Assert.NotEqual(first, second);
    }
}
