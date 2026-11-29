using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Institutions.Domain.ValueObjects;

public sealed class InstitutionIdTests
{
    [Fact]
    public void FromGuid_ShouldCreateInstitutionId_WhenGuidIsValid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var institutionId = InstitutionId.FromGuid(guid);

        // Assert
        Assert.Equal(guid, institutionId.Value);
    }

    [Fact]
    public void Create_ShouldReturnSuccess_WhenGuidIsValid()
    {
        // Arrange
        var guid = Guid.NewGuid();

        // Act
        var result = InstitutionId.Create(guid);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(guid, result.Value.Value);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenGuidIsEmpty()
    {
        // Arrange
        // Act
        var result = InstitutionId.Create(Guid.Empty);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionIdErrors.Required, result.Error);
    }

    [Fact]
    public void New_ShouldGenerateUniqueInstitutionIds()
    {
        // Act
        var first = InstitutionId.New();
        var second = InstitutionId.New();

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

        var first = InstitutionId.FromGuid(guid);
        var second = InstitutionId.FromGuid(guid);

        // Assert
        Assert.Equal(first, second);
    }

    [Fact]
    public void Equals_ShouldReturnFalse_WhenIdsHaveDifferentGuids()
    {
        // Arrange
        var first = InstitutionId.New();
        var second = InstitutionId.New();

        // Assert
        Assert.NotEqual(first, second);
    }
}