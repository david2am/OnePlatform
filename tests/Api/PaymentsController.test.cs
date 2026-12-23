
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using OnePlatform.Api.Payments;
using OnePlatform.Clearing.Payments.Application.Commands;
using OnePlatform.Clearing.Payments.Application.Queries;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Api.Tests.Payments;

public sealed class PaymentsControllerTests
{
    private readonly ISender _sender;
    private readonly PaymentsController _sut;

    public PaymentsControllerTests()
    {
        _sender = Substitute.For<ISender>();
        _sut = new PaymentsController(_sender);

        _sut.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    private static ReceivePaymentRequest CreateValidRequest()
    {
        return new ReceivePaymentRequest(
            MessageId: "MSG-20261222-001",
            EndToEndId: "E2E-20261222-001",
            Amount: 10000,
            Currency: "USD",
            SenderInstitutionId: Guid.NewGuid(),
            DebtorAccountNumber: "1234567890",
            DebtorName: "Debtor Name",
            DebtorInstitutionId: Guid.NewGuid(),
            CreditorAccountNumber: "0987654321",
            CreditorName: "Creditor Name",
            CreditorInstitutionId: Guid.NewGuid(),
            Agents: [],
            InitiatedAt: DateTimeOffset.UtcNow.ToString("O"));
    }

    private static PaymentResponse CreatePaymentResponse()
    {
        return new PaymentResponse(
            EndToEndId.Create("E2E-20261222-001").Value,
            10000,
            Currency.Create("USD").Value,
            Enum.GetValues<PaymentStatus>()[0],
            DateTimeOffset.UtcNow);
    }

    private static Error CreateError(ErrorType type)
    {
        return new Error(
            "Payment.TestError",
            "A test payment error occurred.",
            type);
    }

    private static object? GetAnonymousProperty(
        object? value,
        string propertyName)
    {
        return value?.GetType()
            .GetProperty(propertyName)?
            .GetValue(value);
    }

    // ---------------------------------------------------------
    // Submit
    // ---------------------------------------------------------

    [Fact]
    public async Task Submit_WhenCommandSucceeds_ReturnsAcceptedAtAction()
    {
        // Arrange
        var request = CreateValidRequest();
        var paymentId = PaymentId.Create(Guid.NewGuid()).Value;

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(paymentId)));

        // Act
        var result = await _sut.Submit(request, cts.Token);

        // Assert
        var acceptedResult =
            Assert.IsType<AcceptedAtActionResult>(result);

        Assert.Equal(
            nameof(PaymentsController.GetById),
            acceptedResult.ActionName);

        Assert.Equal(
            paymentId.Value,
            acceptedResult.RouteValues!["id"]);

        Assert.Equal(
            paymentId.Value,
            GetAnonymousProperty(acceptedResult.Value, "paymentId"));

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<PaymentId>>>(message =>
                message.GetType() == typeof(ReceivePaymentCommand) &&
                ((ReceivePaymentCommand)message).MessageId.Value == request.MessageId &&
                ((ReceivePaymentCommand)message).EndToEndId.Value == request.EndToEndId &&
                ((ReceivePaymentCommand)message).Amount.MinorUnits == request.Amount &&
                ((ReceivePaymentCommand)message).Amount.Currency == Currency.Create("USD").Value),
            cts.Token);
    }

    [Fact]
    public async Task Submit_WhenRequestIsInvalid_ReturnsValidationProblem()
    {
        // Arrange
        var request = CreateValidRequest() with
        {
            MessageId = string.Empty
        };

        // Act
        var result = await _sut.Submit(
            request,
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);

        await _sender.DidNotReceive().Send(
            Arg.Any<IRequest<Result<PaymentId>>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Submit_WhenAgentsAreNull_ReturnsValidationProblem()
    {
        // Arrange
        var request = CreateValidRequest() with
        {
            Agents = null!
        };

        // Act
        var result = await _sut.Submit(
            request,
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);

        await _sender.DidNotReceive().Send(
            Arg.Any<IRequest<Result<PaymentId>>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Submit_WhenCommandReturnsValidationFailure_Returns422()
    {
        // Arrange
        var request = CreateValidRequest();

        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<PaymentId>(
                    CreateError(ErrorType.Validation))));

        // Act
        var result = await _sut.Submit(
            request,
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status422UnprocessableEntity,
            objectResult.StatusCode);
    }

    [Fact]
    public async Task Submit_WhenCommandReturnsConflict_Returns409()
    {
        // Arrange
        var request = CreateValidRequest();

        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<PaymentId>(
                    CreateError(ErrorType.Conflict))));

        // Act
        var result = await _sut.Submit(
            request,
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status409Conflict,
            objectResult.StatusCode);
    }

    [Fact]
    public async Task Submit_WhenDependencyIsUnavailable_Returns503()
    {
        // Arrange
        var request = CreateValidRequest();

        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentId>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<PaymentId>(
                    CreateError(ErrorType.DependencyUnavailable))));

        // Act
        var result = await _sut.Submit(
            request,
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status503ServiceUnavailable,
            objectResult.StatusCode);
    }

    // ---------------------------------------------------------
    // GetById
    // ---------------------------------------------------------

    [Fact]
    public async Task GetById_WhenPaymentExists_ReturnsOk()
    {
        // Arrange
        var paymentId = Guid.NewGuid();
        var payment = CreatePaymentResponse();

        using var cts = new CancellationTokenSource();

        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(Result.Success(payment)));

        // Act
        var result = await _sut.GetById(paymentId, cts.Token);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);

        Assert.Same(payment, okResult.Value);

        await _sender.Received(1).Send(
            Arg.Is<IRequest<Result<PaymentResponse>>>(message =>
                message.GetType() == typeof(GetPaymentByIdQuery) &&
                ((GetPaymentByIdQuery)message).Id == paymentId),
            cts.Token);
    }

    [Fact]
    public async Task GetById_WhenPaymentDoesNotExist_Returns404()
    {
        // Arrange
        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<PaymentResponse>(
                    CreateError(ErrorType.NotFound))));

        // Act
        var result = await _sut.GetById(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status404NotFound,
            objectResult.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenDependencyIsUnavailable_Returns503()
    {
        // Arrange
        _sender
            .Send(
                Arg.Any<IRequest<Result<PaymentResponse>>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(
                Result.Failure<PaymentResponse>(
                    CreateError(ErrorType.DependencyUnavailable))));

        // Act
        var result = await _sut.GetById(
            Guid.NewGuid(),
            CancellationToken.None);

        // Assert
        var objectResult = Assert.IsType<ObjectResult>(result);

        Assert.Equal(
            StatusCodes.Status503ServiceUnavailable,
            objectResult.StatusCode);
    }
}
