
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Domain.Entities;

public sealed class ValidationResultTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly ValidationCheckType ValidCheckType =
        Enum.GetValues<ValidationCheckType>()[0];

    [Fact]
    public void Create_WithValidArguments_ShouldReturnSuccess()
    {
        // Arrange
        var paymentId = PaymentId.New();
        var checkedAt = Now;

        // Act
        var result = ValidationResult.Create(
            paymentId,
            ValidCheckType,
            ValidationOutcome.Pass,
            checkedAt,
            Now);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(paymentId, result.Value.PaymentId);
        Assert.Equal(ValidCheckType, result.Value.CheckType);
        Assert.Equal(ValidationOutcome.Pass, result.Value.Outcome);
        Assert.Equal(checkedAt, result.Value.CheckedAt);
    }

    [Fact]
    public void Create_ShouldGenerateNonEmptyGuid()
    {
        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Value.Id);
    }

    [Fact]
    public void Create_ShouldGenerateVersion7Guid()
    {
        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now);

        // Assert
        Assert.Equal(7, result.Value.Id.Version);
    }

    [Fact]
    public void Create_WithNullPaymentId_ShouldReturnPaymentIdRequiredError()
    {
        // Act
        var result = ValidationResult.Create(
            null!,
            ValidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            ValidationResultErrors.PaymentIdRequired,
            result.Error);
    }

    [Fact]
    public void Create_WithInvalidCheckType_ShouldReturnInvalidCheckTypeError()
    {
        // Arrange
        var invalidCheckType = (ValidationCheckType)999;

        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            invalidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            ValidationResultErrors.InvalidCheckType,
            result.Error);
    }

    [Fact]
    public void Create_WithInvalidOutcome_ShouldReturnInvalidOutcomeError()
    {
        // Arrange
        var invalidOutcome = (ValidationOutcome)999;

        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            invalidOutcome,
            Now,
            Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            ValidationResultErrors.InvalidOutcome,
            result.Error);
    }

    [Fact]
    public void Create_WithCheckedAtEqualToNow_ShouldReturnSuccess()
    {
        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithCheckedAtInThePast_ShouldReturnSuccess()
    {
        // Arrange
        var checkedAt = Now.AddHours(-2);

        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            checkedAt,
            Now);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(checkedAt, result.Value.CheckedAt);
    }

    [Fact]
    public void Create_WithCheckedAtExactlyAtAllowedClockSkew_ShouldReturnSuccess()
    {
        // Arrange
        var checkedAt = Now.AddSeconds(60);

        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            checkedAt,
            Now);

        // Assert
        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Create_WithCheckedAtBeyondAllowedClockSkew_ShouldReturnCheckedAtInFutureError()
    {
        // Arrange
        var checkedAt = Now.AddSeconds(61);

        // Act
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            checkedAt,
            Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            ValidationResultErrors.CheckedAtInFuture,
            result.Error);
    }

    [Fact]
    public void Passed_WhenOutcomeIsPass_ShouldReturnTrue()
    {
        // Arrange
        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            ValidationOutcome.Pass,
            Now,
            Now).Value;

        // Act & Assert
        Assert.True(result.Passed);
    }

    [Fact]
    public void Passed_WhenOutcomeIsNotPass_ShouldReturnFalse()
    {
        // Arrange
        var nonPassOutcome = Enum.GetValues<ValidationOutcome>()
            .First(outcome => outcome != ValidationOutcome.Pass);

        var result = ValidationResult.Create(
            PaymentId.New(),
            ValidCheckType,
            nonPassOutcome,
            Now,
            Now).Value;

        // Act & Assert
        Assert.False(result.Passed);
    }
}
