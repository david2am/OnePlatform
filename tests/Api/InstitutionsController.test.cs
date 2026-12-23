
using OnePlatform.Api.Institutions;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Api.Tests.Institutions;

public sealed class RegisterInstitutionRequestTests
{
    [Fact]
    public void ToCommand_ShouldReturnSuccess_WhenRequestIsValid()
    {
        // Arrange
        const string name = "Test Institution";
        const string routingNumber = "021000021";
        const bool isMember = true;

        var request = new RegisterInstitutionRequest(
            name,
            routingNumber,
            isMember);

        // Act
        var result = request.ToCommand();

        // Assert
        Assert.True(result.IsSuccess);

        var command = result.Value;

        Assert.Equal(name, command.Name.Value);
        Assert.Equal(routingNumber, command.RoutingNumber.Value);
        Assert.Equal(isMember, command.IsMember);
    }

    [Fact]
    public void ToCommand_ShouldReturnFailure_WhenNameIsInvalid()
    {
        // Arrange
        var request = new RegisterInstitutionRequest(
            "",
            "021000021",
            true);

        // Act
        var result = request.ToCommand();

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void ToCommand_ShouldReturnFailure_WhenRoutingNumberIsInvalid()
    {
        // Arrange
        var request = new RegisterInstitutionRequest(
            "Test Institution",
            "123456789",
            true);

        // Act
        var result = request.ToCommand();

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void ToCommand_ShouldReturnNameError_WhenNameAndRoutingNumberAreInvalid()
    {
        // Arrange
        var request = new RegisterInstitutionRequest(
            "",
            "123456789",
            true);

        var expectedError = Name.Create("").Error;

        // Act
        var result = request.ToCommand();

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(expectedError, result.Error);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ToCommand_ShouldPreserveMembershipStatus(bool isMember)
    {
        // Arrange
        var request = new RegisterInstitutionRequest(
            "Test Institution",
            "021000021",
            isMember);

        // Act
        var result = request.ToCommand();

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(isMember, result.Value.IsMember);
    }
}
