
using Microsoft.Data.SqlClient;
using NSubstitute;

using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Integrations.Accounts;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Tests.Integrations.Institutions;

public sealed class InstitutionEligibilityAdapterTests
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
    public async Task GetEligibilityAsync_WhenInstitutionIsMember_ReturnsEligible()
    {
        var institutionId = InstitutionId.New();
        var institution = CreateInstitution(isMember: true);

        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(institutionId, cts.Token)
            .Returns(institution);

        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        Assert.Equal(InstitutionEligibility.Eligible, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- INSTITUTION IS NOT A MEMBER ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenInstitutionIsNotMember_ReturnsNotEligible()
    {
        var institutionId = InstitutionId.New();
        var institution = CreateInstitution(isMember: false);

        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(institutionId, cts.Token)
            .Returns(institution);

        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        Assert.Equal(InstitutionEligibility.NotEligible, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- INSTITUTION DOES NOT EXIST ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenInstitutionDoesNotExist_ReturnsNotFound()
    {
        var institutionId = InstitutionId.New();

        using var cts = new CancellationTokenSource();

        _institutions.GetByIdAsync(institutionId, cts.Token)
            .Returns((Institution?)null);

        var result = await _sut.GetEligibilityAsync(
            institutionId,
            cts.Token
        );

        Assert.Equal(InstitutionEligibility.NotFound, result);

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- DEPENDENCY UNAVAILABLE ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenSqlServerIsUnavailable_ThrowsAccountDependencyUnavailableException()
    {
        var institutionId = InstitutionId.New();
        var sqlException = CreateSqlException();

        _institutions.GetByIdAsync(
            institutionId,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<Institution?>(sqlException));

        var thrown = await Assert.ThrowsAsync<AccountDependencyUnavailableException>(
            () => _sut.GetEligibilityAsync(
                institutionId,
                CancellationToken.None
            )
        );

        Assert.Same(sqlException, thrown.InnerException);
    }

    // ---------- UNEXPECTED EXCEPTION PROPAGATION ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenRepositoryThrowsUnexpectedException_PropagatesException()
    {
        var institutionId = InstitutionId.New();

        var exception = new InvalidOperationException(
            "Institution lookup failed."
        );

        _institutions.GetByIdAsync(
            institutionId,
            Arg.Any<CancellationToken>()
        ).Returns(_ => Task.FromException<Institution?>(exception));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.GetEligibilityAsync(
                institutionId,
                CancellationToken.None
            )
        );

        Assert.Same(exception, thrown);
    }

    // ---------- CANCELLATION ----------

    [Fact]
    public async Task GetEligibilityAsync_WhenLookupIsCancelled_PropagatesCancellation()
    {
        var institutionId = InstitutionId.New();

        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        _institutions.GetByIdAsync(
            institutionId,
            cts.Token
        ).Returns(_ => Task.FromCanceled<Institution?>(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.GetEligibilityAsync(
                institutionId,
                cts.Token
            )
        );

        await _institutions.Received(1).GetByIdAsync(
            institutionId,
            cts.Token
        );
    }

    // ---------- TEST HELPERS ----------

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

    private static SqlException CreateSqlException()
    {
        return (SqlException)Activator.CreateInstance(
            typeof(SqlException),
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic,
            binder: null,
            args:
            [
                "Database connection failed.",
                null,
                null,
                Guid.NewGuid()
            ],
            culture: null
        )!;
    }
}
