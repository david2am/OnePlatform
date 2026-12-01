
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Domain.Tests.Entities;

public sealed class ParticipantTests
{
    private static InstitutionId CreateInstitutionId() =>
        InstitutionId.Create(Guid.NewGuid()).Value;

    private static AccountId CreateAccountId() =>
        AccountId.Create(Guid.NewGuid()).Value;

    #region Create

    [Fact]
    public void Create_WithValidData_ShouldSucceed()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var accountId = CreateAccountId();

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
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
        var accountId = CreateAccountId();

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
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
        var accountId = CreateAccountId();

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
        );

        // Assert
        Assert.Equal(institutionId, result.Value.InstitutionId);
    }

    [Fact]
    public void Create_WithValidData_ShouldPreserveAccountId()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var accountId = CreateAccountId();

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
        );

        // Assert
        Assert.Equal(accountId, result.Value.AccountId);
    }

    [Fact]
    public void Create_WithValidData_ShouldPreserveRole()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var accountId = CreateAccountId();
        var role = ParticipantRole.CreditorAgent;

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            role
        );

        // Assert
        Assert.Equal(role, result.Value.Role);
    }

    [Fact]
    public void Create_WithValidData_ShouldSetInitialStatusToProcessing()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var accountId = CreateAccountId();

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
        );

        // Assert
        Assert.Equal(
            ParticipantStatus.Processing,
            result.Value.Status
        );
    }

    #endregion

    #region Validation

    [Fact]
    public void Create_WithInvalidRole_ShouldFail()
    {
        // Arrange
        var institutionId = CreateInstitutionId();
        var accountId = CreateAccountId();
        var invalidRole = (ParticipantRole)999;

        // Act
        var result = Participant.Create(
            institutionId,
            accountId,
            invalidRole
        );

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            ParticipantErrors.InvalidRole,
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
        var accountId = CreateAccountId();

        // Act
        var first = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
        );

        var second = Participant.Create(
            institutionId,
            accountId,
            ParticipantRole.DebtorAgent
        );

        // Assert
        Assert.NotEqual(first.Value.Id, second.Value.Id);
    }

    #endregion
}
