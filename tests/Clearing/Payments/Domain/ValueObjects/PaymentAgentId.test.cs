
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Payments.Domain.ValueObjects;

public sealed class PaymentAgentIdTests
{
    [Fact]
    public void FromGuid_WithValidGuid_ShouldCreateParticipantId()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var participantId = PaymentAgentId.FromGuid(guid);

        // Assert
        Assert.Equal(guid, participantId.Value);
    }

    [Fact]
    public void Create_WithValidGuid_ShouldReturnSuccess()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var result = PaymentAgentId.Create(guid);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(guid, result.Value.Value);
    }

    [Fact]
    public void Create_WithEmptyGuid_ShouldReturnFailure()
    {
        // Arrange
        var guid = Guid.Empty;

        // Act
        var result = PaymentAgentId.Create(guid);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(PaymentAgentErrors.Required, result.Error);
    }

    [Fact]
    public void New_ShouldGenerateNonEmptyGuid()
    {
        // Act
        var participantId = PaymentAgentId.New();

        // Assert
        Assert.NotEqual(Guid.Empty, participantId.Value);
    }

    [Fact]
    public void New_ShouldGenerateVersion7Guid()
    {
        // Act
        var participantId = PaymentAgentId.New();

        // Assert
        Assert.Equal(7, participantId.Value.Version);
    }

    [Fact]
    public void New_ShouldGenerateUniqueIds()
    {
        // Act
        var first = PaymentAgentId.New();
        var second = PaymentAgentId.New();

        // Assert
        Assert.NotEqual(first, second);
    }
}
