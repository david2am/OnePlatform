using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Domain.Entities;

public sealed class ValidationResult : Entity<Guid>
{
  public PaymentId PaymentId { get; }
  public ValidationCheck CheckType { get; }
  public ValidationOutcome Outcome { get; }
  public DateTimeOffset CheckedAt { get; }
  private static readonly TimeSpan AllowedClockSkew =
    TimeSpan.FromSeconds(60);

  public bool Passed => Outcome == ValidationOutcome.Pass;
  private ValidationResult() : base(Guid.Empty)
  {
    PaymentId = null!;
  }

  private ValidationResult(
    Guid id,
    PaymentId paymentId,
    ValidationCheck checkType,
    ValidationOutcome outcome,
    DateTimeOffset checkedAt
  ) : base(id)
  {
    PaymentId = paymentId;
    CheckType = checkType;
    Outcome = outcome;
    CheckedAt = checkedAt;
  }

  public static Result<ValidationResult> Create(
    PaymentId paymentId,
    ValidationCheck checkType,
    ValidationOutcome outcome,
    DateTimeOffset checkedAt)
  {
    if (paymentId is null)
      return Result.Failure<ValidationResult>(
        ValidationResultErrors.PaymentIdRequired);

    if (!Enum.IsDefined(checkType))
      return Result.Failure<ValidationResult>(
        ValidationResultErrors.InvalidCheckType);

    if (!Enum.IsDefined(outcome))
      return Result.Failure<ValidationResult>(
        ValidationResultErrors.InvalidOutcome);

    if (checkedAt > DateTimeOffset.UtcNow.Add(AllowedClockSkew))
      return Result.Failure<ValidationResult>(
          ValidationResultErrors.OccurredAtInFuture);

    return Result.Success<ValidationResult>(
      new(
        Guid.CreateVersion7(),
        paymentId,
        checkType,
        outcome,
        checkedAt)
    );
  }
}

public static class ValidationResultErrors
{
    public static readonly Error PaymentIdRequired = new(
        "ValidationResult.PaymentIdRequired",
        "Payment Id is required.",
        ErrorType.Validation);

    public static readonly Error InvalidCheckType = new(
        "ValidationResult.InvalidCheckType",
        "Validation check type is invalid.",
        ErrorType.Validation);

    public static readonly Error InvalidOutcome = new(
        "ValidationResult.InvalidOutcome",
        "Validation outcome is invalid.",
        ErrorType.Validation);

    public static readonly Error OccurredAtInFuture = new(
        "ValidationResult.OccurredAtInFuture",
        "Event timestamp cannot be in the future.",
        ErrorType.Validation);
}