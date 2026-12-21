using NSubstitute;

using OnePlatform.Clearing.Payments.Application;
using OnePlatform.Clearing.Payments.Application.Exceptions;
using OnePlatform.Clearing.Payments.Application.Validations;
using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Tests.Payments.Application.Validations;

public class DuplicateCheckTests
{
    private readonly IPaymentRepository _payments;
    private readonly DuplicateCheck _sut;

    public DuplicateCheckTests()
    {
        _payments = Substitute.For<IPaymentRepository>();
        _sut = new DuplicateCheck(_payments);
    }

    // ---------- TYPE ----------

    [Fact]
    public void Type_ShouldBeDuplicate()
    {
        Assert.Equal(ValidationCheck.Duplicate, _sut.Type);
    }

    // ---------- EXISTING PAYMENT ----------

    [Fact]
    public async Task RunAsync_WhenPaymentAlreadyExists_ShouldReturnFail()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        _payments.ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            cts.Token
        ).Returns(true);

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Fail, result);

        await _payments.Received(1).ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            cts.Token
        );
    }

    // ---------- NEW PAYMENT ----------

    [Fact]
    public async Task RunAsync_WhenPaymentDoesNotExist_ShouldReturnPass()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        using var cts = new CancellationTokenSource();

        _payments.ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            cts.Token
        ).Returns(false);

        // Act
        var result = await _sut.RunAsync(payment, cts.Token);

        // Assert
        Assert.Equal(ValidationOutcome.Pass, result);

        await _payments.Received(1).ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            cts.Token
        );
    }

    // ---------- DEPENDENCY UNAVAILABLE ----------

    [Fact]
    public async Task RunAsync_WhenRepositoryIsUnavailable_ShouldThrowPaymentCheckUnavailableException()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();

        var dependencyException = new PaymentDependencyUnavailableException(
            "Payment repository is unavailable."
        );

        _payments.ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromException<bool>(dependencyException));

        // Act
        var thrown = await Assert.ThrowsAsync<PaymentCheckUnavailableException>(
            () => _sut.RunAsync(payment, CancellationToken.None)
        );

        // Assert
        Assert.Equal(ValidationCheck.Duplicate, thrown.Check);
        Assert.Same(dependencyException, thrown.InnerException);
    }

    // ---------- UNEXPECTED EXCEPTION ----------

    [Fact]
    public async Task RunAsync_WhenRepositoryThrowsUnexpectedException_ShouldPropagateException()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();
        var exception = new InvalidOperationException("Database error.");

        _payments.ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            Arg.Any<CancellationToken>()
        ).Returns(Task.FromException<bool>(exception));

        // Act
        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => _sut.RunAsync(payment, CancellationToken.None)
        );

        // Assert
        Assert.Same(exception, thrown);
    }

    // ---------- CANCELLATION ----------

    [Fact]
    public async Task RunAsync_WhenRepositoryOperationIsCancelled_ShouldPropagateCancellation()
    {
        // Arrange
        var payment = PaymentCheckTestData.CreatePayment();

        using var cts = new CancellationTokenSource();

        _payments.ExistsAsync(
            payment.SenderInstitutionId,
            payment.MessageId,
            cts.Token
        ).Returns(_ => Task.FromCanceled<bool>(new CancellationToken(canceled: true)));

        // Act
        var thrown = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.RunAsync(payment, cts.Token)
        );

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(thrown);
    }
}