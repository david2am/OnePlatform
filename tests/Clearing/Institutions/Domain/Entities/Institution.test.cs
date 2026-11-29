
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Institutions.Domain.Entities;

public sealed class InstitutionTests
{
    private static Name CreateName() =>
        Name.Create("First National Bank").Value;

    private static RoutingNumber CreateRoutingNumber() =>
        RoutingNumber.Create("021000021").Value;

    [Fact]
    public void Create_ShouldReturnSuccess_WhenInstitutionIsValidNonMember()
    {
        // Arrange
        var name = CreateName();
        var routingNumber = CreateRoutingNumber();

        // Act
        var result = Institution.Create(
            name,
            routingNumber,
            isMember: false,
            membershipSince: null);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id.Value);
        Assert.Equal(name, result.Value.Name);
        Assert.Equal(routingNumber, result.Value.RoutingNumber);
        Assert.False(result.Value.IsMember);
        Assert.Null(result.Value.MembershipSince);
    }

    [Fact]
    public void Create_ShouldReturnSuccess_WhenInstitutionIsValidMember()
    {
        // Arrange
        var name = CreateName();
        var routingNumber = CreateRoutingNumber();
        var membershipSince = DateTimeOffset.UtcNow;

        // Act
        var result = Institution.Create(
            name,
            routingNumber,
            isMember: true,
            membershipSince);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Value.IsMember);
        Assert.Equal(membershipSince, result.Value.MembershipSince);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenNameIsNull()
    {
        // Act
        var result = Institution.Create(
            null!,
            CreateRoutingNumber(),
            isMember: false,
            membershipSince: null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenRoutingNumberIsNull()
    {
        // Act
        var result = Institution.Create(
            CreateName(),
            null!,
            isMember: false,
            membershipSince: null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.RoutingNumberRequired, result.Error);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenMemberHasNoMembershipDate()
    {
        // Act
        var result = Institution.Create(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            membershipSince: null);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.MembershipDateRequired, result.Error);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenNonMemberHasMembershipDate()
    {
        // Arrange
        var membershipSince = DateTimeOffset.UtcNow;

        // Act
        var result = Institution.Create(
            CreateName(),
            CreateRoutingNumber(),
            isMember: false,
            membershipSince);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.MembershipDateNotAllowed, result.Error);
    }

    [Fact]
    public void EnrollAsMember_ShouldReturnSuccess_WhenInstitutionIsNotMember()
    {
        // Arrange
        var institution = Institution.Create(
            CreateName(),
            CreateRoutingNumber(),
            isMember: false,
            membershipSince: null).Value;

        var membershipSince = DateTimeOffset.UtcNow;

        // Act
        var result = institution.EnrollAsMember(membershipSince);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(institution.IsMember);
        Assert.Equal(membershipSince, institution.MembershipSince);
    }

    [Fact]
    public void EnrollAsMember_ShouldReturnFailure_WhenInstitutionIsAlreadyMember()
    {
        // Arrange
        var originalMembershipDate = DateTimeOffset.UtcNow.AddDays(-30);

        var institution = Institution.Create(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            originalMembershipDate).Value;

        var newMembershipDate = DateTimeOffset.UtcNow;

        // Act
        var result = institution.EnrollAsMember(newMembershipDate);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.AlreadyMember, result.Error);
    }

    [Fact]
    public void EnrollAsMember_ShouldPreserveState_WhenEnrollmentFails()
    {
        // Arrange
        var originalMembershipDate = DateTimeOffset.UtcNow.AddDays(-30);

        var institution = Institution.Create(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            originalMembershipDate).Value;

        // Act
        var result = institution.EnrollAsMember(
            DateTimeOffset.UtcNow);

        // Assert
        Assert.True(result.IsFailure);
        Assert.True(institution.IsMember);
        Assert.Equal(originalMembershipDate, institution.MembershipSince);
    }
}
