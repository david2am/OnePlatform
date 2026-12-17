using NSubstitute;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Integrations.Payments;

namespace OnePlatform.Clearing.Integrations.Tests.Payments;

public sealed class InstitutionMembershipAdapterTests
{
    private readonly IInstitutionRepository _institutions;
    private readonly InstitutionMembershipAdapter _sut;

    public InstitutionMembershipAdapterTests()
    {
        _institutions = Substitute.For<IInstitutionRepository>();
        _sut = new InstitutionMembershipAdapter(_institutions);
    }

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

    [Fact]
    public async Task IsActiveMemberAsync_WhenRepositoryThrows_ShouldPropagateException()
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

        await _institutions
            .Received(1)
            .IsActiveMemberAsync(
                institutionId,
                CancellationToken.None
            );
    }
}