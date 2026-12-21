using Microsoft.Data.SqlClient;
using NSubstitute;

using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Integrations.Payments;
using OnePlatform.Clearing.Payments.Application.Exceptions;

namespace OnePlatform.Clearing.Tests.Integrations.Payments;

public sealed class InstitutionMembershipAdapterTests
{
    private readonly IInstitutionRepository _institutions;
    private readonly InstitutionMembershipAdapter _sut;

    public InstitutionMembershipAdapterTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();
        _sut = new InstitutionMembershipAdapter(_institutions);
    }

    // ---------- ACTIVE MEMBER ----------

    [Fact]
    public async Task IsActiveMemberAsync_WhenInstitutionIsActiveMember_ShouldReturnTrue()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        using var cts = new CancellationTokenSource();

        _institutions
            .IsActiveMemberAsync(institutionId, cts.Token)
            .Returns(Task.FromResult(true));

        // Act
        var result = await _sut.IsActiveMemberAsync(
            institutionId,
            cts.Token
        );

        // Assert
        Assert.True(result);

        await _institutions
            .Received(1)
            .IsActiveMemberAsync(institutionId, cts.Token);
    }

    // ---------- NOT AN ACTIVE MEMBER ----------

    [Fact]
    public async Task IsActiveMemberAsync_WhenInstitutionIsNotActiveMember_ShouldReturnFalse()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        using var cts = new CancellationTokenSource();

        _institutions
            .IsActiveMemberAsync(institutionId, cts.Token)
            .Returns(Task.FromResult(false));

        // Act
        var result = await _sut.IsActiveMemberAsync(
            institutionId,
            cts.Token
        );

        // Assert
        Assert.False(result);

        await _institutions
            .Received(1)
            .IsActiveMemberAsync(institutionId, cts.Token);
    }

    // ---------- ARGUMENT FORWARDING ----------

    [Fact]
    public async Task IsActiveMemberAsync_ShouldForwardInstitutionIdAndCancellationToken()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        using var cts = new CancellationTokenSource();

        _institutions
            .IsActiveMemberAsync(
                Arg.Any<InstitutionId>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult(true));

        // Act
        await _sut.IsActiveMemberAsync(institutionId, cts.Token);

        // Assert
        await _institutions
            .Received(1)
            .IsActiveMemberAsync(institutionId, cts.Token);
    }

    // ---------- DEPENDENCY UNAVAILABLE ----------

    [Fact]
    public async Task IsActiveMemberAsync_WhenRepositoryThrowsSqlException_ShouldThrowPaymentDependencyUnavailableException()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var sqlException = CreateSqlException();

        _institutions
            .IsActiveMemberAsync(
                Arg.Any<InstitutionId>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromException<bool>(sqlException));

        // Act
        var thrown = await Assert.ThrowsAsync<PaymentDependencyUnavailableException>(
            () => _sut.IsActiveMemberAsync(
                institutionId,
                CancellationToken.None
            )
        );

        // Assert
        Assert.Same(sqlException, thrown.InnerException);
    }

    // ---------- UNEXPECTED EXCEPTION ----------

    [Fact]
    public async Task IsActiveMemberAsync_WhenRepositoryThrowsUnexpectedException_ShouldPropagateException()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        var exception = new InvalidOperationException("Repository failure");

        _institutions
            .IsActiveMemberAsync(
                Arg.Any<InstitutionId>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => Task.FromException<bool>(exception));

        // Act
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.IsActiveMemberAsync(
                institutionId,
                CancellationToken.None
            )
        );

        // Assert
        Assert.Same(exception, thrown);
    }

    // ---------- CANCELLATION ----------

    [Fact]
    public async Task IsActiveMemberAsync_WhenRepositoryOperationIsCancelled_ShouldPropagateCancellation()
    {
        // Arrange
        var institutionId = InstitutionId.New();
        using var cts = new CancellationTokenSource();

        _institutions
            .IsActiveMemberAsync(
                institutionId,
                cts.Token
            )
            .Returns(_ => Task.FromCanceled<bool>(
                new CancellationToken(canceled: true)
            ));

        // Act
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.IsActiveMemberAsync(
                institutionId,
                cts.Token
            )
        );

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(thrown);
    }

    // ---------- HELPERS ----------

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