
using NSubstitute;

using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Composition.Institutions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Composition.Tests.Institutions;

public class InstitutionEligibilityAdapterTests
{
    private readonly IInstitutionRepository _institutions;
    private readonly InstitutionEligibilityAdapter _sut;

    public InstitutionEligibilityAdapterTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();
        _sut = new InstitutionEligibilityAdapter(_institutions);
    }

    // ---------- INSTITUTION IS AN ACTIVE MEMBER ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenInstitutionIsMember_ShouldReturnEligible()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var institution = CreateInstitution(isMember: true);

        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(
            institutionId,
            cts.Token
        ).Returns(Task.FromResult<Institution?>(institution));

        // Act
        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        // Assert
        Assert.Equal(InstitutionEligibility.Eligible, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- INSTITUTION IS NOT A MEMBER ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenInstitutionIsNotMember_ShouldReturnNotEligible()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var institution = CreateInstitution(isMember: false);

        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(
            institutionId,
            cts.Token
        ).Returns(Task.FromResult<Institution?>(institution));

        // Act
        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        // Assert
        Assert.Equal(InstitutionEligibility.NotEligible, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- INSTITUTION DOES NOT EXIST ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenInstitutionDoesNotExist_ShouldReturnNotFound()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(
            institutionId,
            cts.Token
        ).Returns(Task.FromResult<Institution?>(null));

        // Act
        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        // Assert
        Assert.Equal(InstitutionEligibility.NotFound, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- EXCEPTION PROPAGATION ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenRepositoryThrows_ShouldPropagateException()
    {
        // Arrange
        var institutionId = InstitutionId.New();

        var exception = new InvalidOperationException(
            "Institution lookup failed."
        );

        _institutions.GetByIdAsync(
            institutionId,
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromException<Institution?>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetEligibilityAsync(
                institutionId,
                CancellationToken.None
            )
        );

        Assert.Same(exception, thrown);
    }

    // ---------- TEST DATA ----------

    private static Institution CreateInstitution(bool isMember)
    {
        var name = Name.Create("Test Credit Union").Value;
        var routingNumber = RoutingNumber.Create("021000021").Value;

        var result = Institution.Register(
            name,
            routingNumber,
            isMember,
            DateTimeOffset.UtcNow
        );

        Assert.True(result.IsSuccess);

        return result.Value;
    }
}
