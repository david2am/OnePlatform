
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Domain.Entities;

public sealed class StatusEventTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly PaymentEventType ValidEventType =
        Enum.GetValues<PaymentEventType>()[0];

    [Fact]
    public void Create_WithValidArguments_ShouldReturnSuccess()
    {
        // Arrange
        var paymentId = PaymentId.New();
        const string details = "Payment was successfully approved.";

        // Act
        var result = StatusEvent.Create(
            paymentId,
            ValidEventType,
            Now,
            details);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(paymentId, result.Value.PaymentId);
        Assert.Equal(ValidEventType, result.Value.EventType);
        Assert.Equal(Now, result.Value.OccurredAt);
        Assert.Equal(details, result.Value.Details);
    }

    [Fact]
    public void Create_ShouldGenerateNonEmptyGuid()
    {
        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            null);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Value.Id);
    }

    [Fact]
    public void Create_ShouldGenerateVersion7Guid()
    {
        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            null);

        // Assert
        Assert.Equal(7, result.Value.Id.Version);
    }

    [Fact]
    public void Create_WithNullPaymentId_ShouldReturnPaymentIdRequiredError()
    {
        // Act
        var result = StatusEvent.Create(
            null!,
            ValidEventType,
            Now,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            StatusEventErrors.PaymentIdRequired,
            result.Error);
    }

    [Fact]
    public void Create_WithInvalidEventType_ShouldReturnInvalidEventTypeError()
    {
        // Arrange
        var invalidEventType = (PaymentEventType)999;

        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            invalidEventType,
            Now,
            null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            StatusEventErrors.InvalidEventType,
            result.Error);
    }

    [Fact]
    public void Create_WithNullDetails_ShouldReturnSuccess()
    {
        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            null);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Details);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t")]
    [InlineData("\n")]
    public void Create_WithWhitespaceDetails_ShouldNormalizeToNull(string details)
    {
        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            details);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.Value.Details);
    }

    [Fact]
    public void Create_WithExactlyMaxDetailsLength_ShouldReturnSuccess()
    {
        // Arrange
        var details = new string('A', StatusEvent.MaxDetailsLength);

        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            details);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(details, result.Value.Details);
        Assert.Equal(
            StatusEvent.MaxDetailsLength,
            result.Value.Details!.Length);
    }

    [Fact]
    public void Create_WithDetailsExceedingMaxLength_ShouldReturnDetailsTooLongError()
    {
        // Arrange
        var details = new string('A', StatusEvent.MaxDetailsLength + 1);

        // Act
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            details);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            StatusEventErrors.DetailsTooLong,
            result.Error);
    }

    [Fact]
    public void HasDetails_WhenDetailsExist_ShouldReturnTrue()
    {
        // Arrange
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            "Payment approved.").Value;

        // Act & Assert
        Assert.True(result.HasDetails);
    }

    [Fact]
    public void HasDetails_WhenDetailsAreNull_ShouldReturnFalse()
    {
        // Arrange
        var result = StatusEvent.Create(
            PaymentId.New(),
            ValidEventType,
            Now,
            null).Value;

        // Act & Assert
        Assert.False(result.HasDetails);
    }
}
