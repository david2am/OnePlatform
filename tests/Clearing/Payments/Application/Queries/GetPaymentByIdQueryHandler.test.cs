
using NSubstitute;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Queries;
using OnePlatform.Clearing.Payments.Domain.Entities;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Application.Tests.Queries;

public sealed class GetPaymentByIdQueryHandlerTests
{
    private readonly IPaymentRepository _payments;
    private readonly GetPaymentByIdQueryHandler _sut;

    public GetPaymentByIdQueryHandlerTests()
    {
        _payments = Substitute.For<IPaymentRepository>();
        _sut = new GetPaymentByIdQueryHandler(_payments);
    }

    // ---------- 1. SUCCESS ----------

    [Fact]
    public async Task Handle_WithExistingPayment_ReturnsMappedPaymentResponse()
    {
        // Arrange
        var payment = CreatePayment();

        _payments
            .GetByIdAsync(payment.Id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Payment?>(payment));

        var query = new GetPaymentByIdQuery(payment.Id.Value);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsSuccess);

        Assert.Equal(payment.EndToEndId, result.Value.EndToEndId);
        Assert.Equal(125.75m, result.Value.Amount);
        Assert.Equal(payment.Amount.Currency, result.Value.Currency);
        Assert.Equal(payment.Status, result.Value.Status);
        Assert.Equal(payment.InitiatedAt, result.Value.InitiatedAt);

        await _payments.Received(1).GetByIdAsync(
            payment.Id,
            Arg.Any<CancellationToken>()
        );
    }

    // ---------- 2. INVALID ID ----------

    [Fact]
    public async Task Handle_WithEmptyGuid_ReturnsPaymentIdRequiredFailure()
    {
        // Arrange
        var query = new GetPaymentByIdQuery(Guid.Empty);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(PaymentIdErrors.Required, result.Error);

        await _payments.DidNotReceive().GetByIdAsync(
            Arg.Any<PaymentId>(),
            Arg.Any<CancellationToken>()
        );
    }

    // ---------- 3. PAYMENT NOT FOUND ----------

    [Fact]
    public async Task Handle_WithNonExistingPayment_ReturnsPaymentNotFoundFailure()
    {
        // Arrange
        var paymentId = Guid.CreateVersion7();

        _payments
            .GetByIdAsync(
                Arg.Any<PaymentId>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Task.FromResult<Payment?>(null));

        var query = new GetPaymentByIdQuery(paymentId);

        // Act
        var result = await _sut.Handle(query, CancellationToken.None);

        // Assert
        Assert.True(result.IsFailure);
        Assert.Equal(
            PaymentApplicationErrors.PaymentNotFound,
            result.Error
        );

        await _payments.Received(1).GetByIdAsync(
            Arg.Is<PaymentId>(id => id.Value == paymentId),
            Arg.Any<CancellationToken>()
        );
    }

    // ---------- 4. REPOSITORY EXCEPTION ----------

  [Fact]
  public async Task Handle_WhenRepositoryThrows_PropagatesException()
  {
    // Arrange
    var paymentId = Guid.CreateVersion7();

    _payments
      .GetByIdAsync(
          Arg.Any<PaymentId>(),
          Arg.Any<CancellationToken>()
      )
      .Returns(
          _ => Task.FromException<Payment?>(
              new InvalidOperationException("Database failure.")
          )
      );

    var query = new GetPaymentByIdQuery(paymentId);

    // Act & Assert
    await Assert.ThrowsAsync<InvalidOperationException>(
        () => _sut.Handle(query, CancellationToken.None)
    );
  }
    // ---------- 5. CANCELLATION ----------


  [Fact]
  public async Task Handle_WhenRepositoryOperationIsCancelled_PropagatesCancellation()
  {
    // Arrange
    var paymentId = Guid.CreateVersion7();

    using var cts = new CancellationTokenSource();
    await cts.CancelAsync();

    _payments
    .GetByIdAsync(
        Arg.Any<PaymentId>(),
        Arg.Any<CancellationToken>()
    )
    .Returns(
        _ => Task.FromException<Payment?>(
            new OperationCanceledException()
        )
    );

    var query = new GetPaymentByIdQuery(paymentId);

    // Act & Assert
    await Assert.ThrowsAnyAsync<OperationCanceledException>(
        () => _sut.Handle(query, cts.Token)
    );

    await _payments.Received(1).GetByIdAsync(
        Arg.Any<PaymentId>(),
        cts.Token
    );
  }

    // ---------- TEST DATA ----------

    private static Payment CreatePayment()
    {
        var debtorInstitutionId =
            InstitutionId.FromGuid(Guid.CreateVersion7());

        var creditorInstitutionId =
            InstitutionId.FromGuid(Guid.CreateVersion7());

        var currency = Currency.Create("USD").Value;
        var amount = Money.Create(12575, currency).Value;

        var debtor = PaymentParty.Create(
            AccountNumber.Create("DEBTOR-001").Value,
            Name.Create("Debtor Institution").Value,
            debtorInstitutionId
        ).Value;

        var creditor = PaymentParty.Create(
            AccountNumber.Create("CREDITOR-001").Value,
            Name.Create("Creditor Institution").Value,
            creditorInstitutionId
        ).Value;

        var agents = new[]
        {
            PaymentAgent.Create(
                debtorInstitutionId,
                PaymentAgentRole.DebtorAgent
            ).Value,

            PaymentAgent.Create(
                creditorInstitutionId,
                PaymentAgentRole.CreditorAgent
            ).Value
        };

        var initiatedAt = DateTimeOffset.UtcNow;

        return Payment.Receive(
            MessageId.Create("MESSAGE-001").Value,
            EndToEndId.Create("E2E-001").Value,
            amount,
            debtorInstitutionId,
            debtor,
            creditor,
            agents,
            initiatedAt,
            initiatedAt
        ).Value;
    }
}
