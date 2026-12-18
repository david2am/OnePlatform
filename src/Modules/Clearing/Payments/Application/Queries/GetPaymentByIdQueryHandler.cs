
using OnePlatform.Clearing.Payments.Application.Errors;
using OnePlatform.Clearing.Payments.Application.Telemetry;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Application.Queries;

public sealed class GetPaymentByIdQueryHandler
  : IQueryHandler<GetPaymentByIdQuery, PaymentResponse>
{
  private readonly IPaymentRepository _payments;

  public GetPaymentByIdQueryHandler(IPaymentRepository payments)
  {
    _payments = payments;
  }
  public async Task<Result<PaymentResponse>> Handle(
    GetPaymentByIdQuery request,
    CancellationToken ct
  )
  {
    using var activity = PaymentTelemetry
      .ActivitySource
      .StartActivity(
        PaymentTelemetry.Activities.GetPaymentById
      );
    activity?.SetTag(PaymentTelemetry.Tags.Operation, "get_by_id");

    var idResult = PaymentId.Create(request.Id);
    if (idResult.IsFailure)
    {
      activity?.SetTag(
        PaymentTelemetry.Tags.Result,
        PaymentTelemetry.Results.InvalidId
      );
      return Result.Failure<PaymentResponse>(idResult.Error);
    }

    var payment = await _payments.GetByIdAsync(idResult.Value, ct);

    if (payment is null)
    {
      activity?.SetTag(
        PaymentTelemetry.Tags.Result,
        PaymentTelemetry.Results.NotFound
      );
      return Result.Failure<PaymentResponse>(
        PaymentApplicationErrors.PaymentNotFound
      );
    }

    var response = new PaymentResponse(
      payment.EndToEndId,
      payment.Amount.ToMajorUnits(),
      payment.Amount.Currency,
      payment.Status,
      payment.InitiatedAt
    );

    activity?.SetTag(
      PaymentTelemetry.Tags.Result,
      PaymentTelemetry.Results.Success
    );
    return Result.Success(response);
  }
}