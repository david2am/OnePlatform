
using NSubstitute;

using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Tests.Payments.Application.Validations;

public class AccountCheckTests
{
    private readonly IAccountEligibilityProvider _provider;
    private readonly AccountCheck _sut;

    public AccountCheckTests()
    {
        _provider = Substitute.For<IAccountEligibilityProvider>();
        _sut = new AccountCheck(_provider);
    }

    // ---------- TYPE ----------

    [Fact]
    public void Type_ShouldBeAccount()
    {
        Assert.Equal(ValidationCheck.Account, _sut.Type);
    }

    // ---------- ALL ELIGIBLE ----------

    [Fact]
    public async Task RunAsync_WhenAllAccountsAreEligible_ShouldReturnPass()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        foreach (var agent in payment.Agents)
        {
            _provider.IsEligibleAsync(
                agent.InstitutionId,
                payment.Amount.Currency,
                cts.Token
            ).Returns(true);
        }

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Pass, result);

        foreach (var agent in payment.Agents)
        {
            await _provider.Received(1).IsEligibleAsync(
                agent.InstitutionId,
                payment.Amount.Currency,
                cts.Token
            );
        }
    }

    // ---------- INELIGIBLE ACCOUNT ----------

    [Fact]
    public async Task RunAsync_WhenAnAccountIsNotEligible_ShouldReturnFail()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        var ineligibleAgent = payment.Agents.Last();

        foreach (var agent in payment.Agents)
        {
            _provider.IsEligibleAsync(
                agent.InstitutionId,
                payment.Amount.Currency,
                cts.Token
            ).Returns(agent.InstitutionId != ineligibleAgent.InstitutionId);
        }

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Fail, result);
    }

    // ---------- SHORT CIRCUIT ----------

    [Fact]
    public async Task RunAsync_WhenFirstAccountIsNotEligible_ShouldStopChecking()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        var agents = payment.Agents.ToArray();

        var firstAgent = agents[0];
        var secondAgent = agents[1];

        _provider.IsEligibleAsync(
            firstAgent.InstitutionId,
            payment.Amount.Currency,
            cts.Token
        ).Returns(false);

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Fail, result);

        await _provider.Received(1).IsEligibleAsync(
            firstAgent.InstitutionId,
            payment.Amount.Currency,
            cts.Token
        );

        await _provider.DidNotReceive().IsEligibleAsync(
            secondAgent.InstitutionId,
            payment.Amount.Currency,
            cts.Token
        );
    }

    // ---------- EXCEPTION PROPAGATION ----------

    [Fact]
    public async Task RunAsync_WhenProviderThrows_ShouldPropagateException()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        var exception = new InvalidOperationException("Account lookup failed.");

        var firstAgent = payment.Agents.First();

        _provider.IsEligibleAsync(
            firstAgent.InstitutionId,
            payment.Amount.Currency,
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromException<bool>(exception));

        // Act & Assert
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.RunAsync(payment, CancellationToken.None)
        );

        Assert.Same(exception, thrown);
    }
}
