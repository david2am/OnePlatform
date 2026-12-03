
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Institutions.Domain.Entities;

public sealed class InstitutionTests
{
    private static readonly DateTimeOffset Now =
        new(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);

    private static Name CreateName() =>
        Name.Create("First National Bank").Value;

    private static RoutingNumber CreateRoutingNumber() =>
        RoutingNumber.Create("021000021").Value;

    [Fact]
    public void Create_ShouldReturnSuccess_WhenInstitutionIsValidNonMember()
    {
        // Act
        var result = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: false,
            now: Now);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id.Value);
        Assert.Equal(CreateName(), result.Value.Name);
        Assert.Equal(CreateRoutingNumber(), result.Value.RoutingNumber);
        Assert.False(result.Value.IsMember);
        Assert.Null(result.Value.MembershipSince);
    }

    [Fact]
    public void Create_ShouldReturnSuccess_WhenInstitutionIsValidMember()
    {
        // Act
        var result = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            now: Now);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotEqual(Guid.Empty, result.Value.Id.Value);
        Assert.True(result.Value.IsMember);
        Assert.Equal(Now, result.Value.MembershipSince);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenNameIsNull()
    {
        // Act
        var result = Institution.Register(
            null!,
            CreateRoutingNumber(),
            isMember: false,
            now: Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.NameRequired, result.Error);
    }

    [Fact]
    public void Create_ShouldReturnFailure_WhenRoutingNumberIsNull()
    {
        // Act
        var result = Institution.Register(
            CreateName(),
            null!,
            isMember: false,
            now: Now);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.RoutingNumberRequired, result.Error);
    }

    [Fact]
    public void Create_ShouldNormalizeMembershipDateToUtc_WhenInstitutionIsMember()
    {
        // Arrange
        var creationTime = Now.ToOffset(TimeSpan.FromHours(-5));

        // Act
        var result = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            now: creationTime);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            creationTime.ToUniversalTime(),
            result.Value.MembershipSince);

        Assert.Equal(
            TimeSpan.Zero,
            result.Value.MembershipSince!.Value.Offset);
    }

    [Fact]
    public void EnrollAsMember_ShouldReturnSuccess_WhenInstitutionIsNotMember()
    {
        // Arrange
        var institution = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: false,
            now: Now).Value;

        // Act
        var result = institution.EnrollAsMember(Now);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(institution.IsMember);
        Assert.Equal(Now, institution.MembershipSince);
    }

    [Fact]
    public void EnrollAsMember_ShouldNormalizeMembershipDateToUtc()
    {
        // Arrange
        var institution = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: false,
            now: Now).Value;

        var enrollmentTime = Now.ToOffset(TimeSpan.FromHours(-5));

        // Act
        var result = institution.EnrollAsMember(enrollmentTime);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(
            enrollmentTime.ToUniversalTime(),
            institution.MembershipSince);

        Assert.Equal(
            TimeSpan.Zero,
            institution.MembershipSince!.Value.Offset);
    }

    [Fact]
    public void EnrollAsMember_ShouldReturnFailure_WhenInstitutionIsAlreadyMember()
    {
        // Arrange
        var institution = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            now: Now).Value;

        // Act
        var result = institution.EnrollAsMember(Now.AddDays(1));

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.AlreadyMember, result.Error);
    }

    [Fact]
    public void EnrollAsMember_ShouldPreserveState_WhenEnrollmentFails()
    {
        // Arrange
        var institution = Institution.Register(
            CreateName(),
            CreateRoutingNumber(),
            isMember: true,
            now: Now).Value;

        var originalMembershipDate = institution.MembershipSince;

        // Act
        var result = institution.EnrollAsMember(Now.AddDays(1));

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(InstitutionErrors.AlreadyMember, result.Error);
        Assert.True(institution.IsMember);
        Assert.Equal(originalMembershipDate, institution.MembershipSince);
    }
}
