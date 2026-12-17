
using NSubstitute;

using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Tests.Payments.Application.Validations;

public class MembershipCheckTests
{
    private readonly IInstitutionMembershipProvider _provider;
    private readonly MembershipCheck _sut;

    public MembershipCheckTests()
    {
        _provider = Substitute.For<IInstitutionMembershipProvider>();
        _sut = new MembershipCheck(_provider);
    }

    // ---------- TYPE ----------

    [Fact]
    public void Type_ShouldBeMembership()
    {
        Assert.Equal(ValidationCheck.Membership, _sut.Type);
    }

    // ---------- ALL ACTIVE ----------

    [Fact]
    public async Task RunAsync_WhenAllInstitutionsAreActiveMembers_ShouldReturnPass()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        foreach (var agent in payment.Agents)
        {
            _provider.IsActiveMemberAsync(
                agent.InstitutionId,
                cts.Token
            ).Returns(true);
        }

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Pass, result);

        foreach (var agent in payment.Agents)
        {
            await _provider.Received(1).IsActiveMemberAsync(
                agent.InstitutionId,
                cts.Token
            );
        }
    }

    // ---------- INACTIVE INSTITUTION ----------

    [Fact]
    public async Task RunAsync_WhenAnInstitutionIsNotAnActiveMember_ShouldReturnFail()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        var inactiveAgent = payment.Agents.Last();

        foreach (var agent in payment.Agents)
        {
            _provider.IsActiveMemberAsync(
                agent.InstitutionId,
                cts.Token
            ).Returns(agent.InstitutionId != inactiveAgent.InstitutionId);
        }

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Fail, result);
    }

    // ---------- SHORT CIRCUIT ----------

    [Fact]
    public async Task RunAsync_WhenFirstInstitutionIsInactive_ShouldStopChecking()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        var agents = payment.Agents.ToArray();

        var firstAgent = agents[0];
        var secondAgent = agents[1];

        _provider.IsActiveMemberAsync(
            firstAgent.InstitutionId,
            cts.Token
        ).Returns(false);

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Fail, result);

        await _provider.Received(1).IsActiveMemberAsync(
            firstAgent.InstitutionId,
            cts.Token
        );

        await _provider.DidNotReceive().IsActiveMemberAsync(
            secondAgent.InstitutionId,
            cts.Token
        );
    }

    // ---------- EXCEPTION PROPAGATION ----------

    [Fact]
    public async Task RunAsync_WhenProviderThrows_ShouldPropagateException()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        var exception = new InvalidOperationException("Membership lookup failed.");

        var firstAgent = payment.Agents.First();

        _provider.IsActiveMemberAsync(
            firstAgent.InstitutionId,
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromException<bool>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.RunAsync(payment, CancellationToken.None)
        );

        Assert.Same(exception, thrown);
    }
}
