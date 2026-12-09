
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Domain.Tests.Entities;

public sealed class PaymentAgentTests
{
    private static InstitutionId CreateInstitutionId() =>
        InstitutionId.Create(Guid.NewGuid()).Value;

    #region Create

    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        // Arrange
        var institutionId = CreateInstitutionId();

        // Act
        var result = PaymentAgent.Create(
            institutionId,
            PaymentAgentRole.DebtorAgent
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
    }

    [Fact]
    public void Create_WithValidData_ShouldGenerateParticipantId()
    {
        // Arrange
        var institutionId = CreateInstitutionId();

        // Act
        var result = PaymentAgent.Create(
            institutionId,
            PaymentAgentRole.DebtorAgent
        );

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id.Value);
    }

    [Fact]
    public void Create_WithValidData_ShouldPreserveInstitutionId()
    {
        // Arrange
        var institutionId = CreateInstitutionId();

        // Act
        var result = PaymentAgent.Create(
            institutionId,
            PaymentAgentRole.DebtorAgent
        );

        // Assert
        Assert.Equal(institutionId, result.Value.InstitutionId);
    }

    [Fact]
    public void Create_WithValidData_ShouldPreserveRole()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var role = PaymentAgentRole.CreditorAgent;

        // Act
        var result = PaymentAgent.Create(
            institutionId,
            role
        );

        // Assert
        Assert.Equal(role, result.Value.Role);
    }

    #endregion

    #region Validation

    [Fact]
    public void Create_WithInvalidRole_ShouldFail()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var invalidRole = (PaymentAgentRole)999;

        // Act
        var result = PaymentAgent.Create(
            institutionId,
            invalidRole
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            PaymentAgentErrors.InvalidRole,
            result.Error
        );
    }

    #endregion

    #region Identity

    [Fact]
    public void Create_MultipleParticipants_ShouldGenerateDifferentIds()
    {
        // Arrange
        var institutionId = CreateInstitutionId();

        // Act
        var first = PaymentAgent.Create(
            institutionId,
            PaymentAgentRole.DebtorAgent
        );

        var second = PaymentAgent.Create(
            institutionId,
            PaymentAgentRole.DebtorAgent
        );

        // Assert
        Assert.NotEqual(first.Value.Id, second.Value.Id);
    }

    #endregion
}
