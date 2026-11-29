
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Accounts.Domain.ValueObjects;

public sealed class AccountIdTests
{
    [Fact]
    public void FromGuid_ShouldCreateAccountId_WhenGuidIsValid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var accountId = AccountId.FromGuid(guid);

        // Assert
        Assert.Equal(guid, accountId.Value);
    }

    [Fact]
    public void Create_ShouldReturnSuccess_WhenGuidIsValid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var result = AccountId.Create(guid);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(guid, result.Value.Value);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenGuidIsEmpty()
    {
        // Arrange
        var guid = Guid.Empty;

        // Act
        var result = AccountId.Create(guid);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(AccountIdErrors.Required, result.Error);
    }

    [Fact]
    public void New_ShouldGenerateUniqueAccountIds()
    {
        // Act
        var first = AccountId.New();
        var second = AccountId.New();

        // Assert
        Assert.NotEqual(Guid.Empty, first.Value);
        Assert.NotEqual(Guid.Empty, second.Value);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_ShouldReturnTrue_WhenIdsHaveSameGuid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        var first = AccountId.FromGuid(guid);
        var second = AccountId.FromGuid(guid);

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Equals_ShouldReturnFalse_WhenIdsHaveDifferentGuids()
    {
        // Arrange
        var first = AccountId.New();
        var second = AccountId.New();

        // Assert
        Assert.NotEqual(first, second);
    }
}
