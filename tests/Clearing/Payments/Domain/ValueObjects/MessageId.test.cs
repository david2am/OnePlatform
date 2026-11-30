
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Domain.ValueObjects;

public sealed class MessageIdTests
{
    [Fact]
    public void Create_WithValidValue_ShouldReturnSuccess()
    {
        // Arrange
        const string value = "MSG-123456";

        // Act
        var result = MessageId.Create(value);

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
        var result = MessageId.Create(value!);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(MessageIdErrors.Required, result.Error);
    }

    [Fact]
    public void Create_WithExactlyMaxLength_ShouldReturnSuccess()
    {
        // Arrange
        var value = new string('A', MessageId.MaxLength);

        // Act
        var result = MessageId.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
        Assert.Equal(MessageId.MaxLength, result.Value.Value.Length);
    }

    [Fact]
    public void Create_WithValueExceedingMaxLength_ShouldReturnTooLongError()
    {
        // Arrange
        var value = new string('A', MessageId.MaxLength + 1);

        // Act
        var result = MessageId.Create(value);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(MessageIdErrors.TooLong, result.Error);
    }

    [Fact]
    public void Create_WithSingleCharacter_ShouldReturnSuccess()
    {
        // Arrange
        const string value = "A";

        // Act
        var result = MessageId.Create(value);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(value, result.Value.Value);
    }

    [Fact]
    public void ToString_ShouldReturnValue()
    {
        // Arrange
        const string value = "MSG-123456";
        var messageId = MessageId.Create(value).Value;

        // Act
        var result = messageId.ToString();

        // Assert
        Assert.Equal(value, result);
    }
}
