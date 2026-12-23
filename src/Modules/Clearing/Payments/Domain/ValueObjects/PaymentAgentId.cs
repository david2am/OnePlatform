using OnePlatform.Clearing.Shared.Domain.Results;
using OnePlatform.Clearing.Shared.Domain.Entities;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record PaymentAgentId : IGuidId<PaymentAgentId>
{
  public Guid Value { get; }

  private PaymentAgentId(Guid value) => Value = value;

  public static PaymentAgentId FromGuid(Guid value) => new(value);

  public static Result<PaymentAgentId> Create(Guid value) =>
    value == Guid.Empty
      ? Result.Failure<PaymentAgentId>(PaymentAgentErrors.Required)
      : Result.Success(new PaymentAgentId(value));

  public static PaymentAgentId New() => new(Guid.CreateVersion7());
}

public static class PaymentAgentErrors
{
    public static readonly Error Required = new(
        "PaymentAgentId.Required",
        "PaymentAgentId is required.",
        ErrorType.Validation);
}