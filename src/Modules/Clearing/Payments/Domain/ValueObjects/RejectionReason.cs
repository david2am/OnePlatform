using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;
/// Structured reason for rejecting a payment, so it can later be mapped
/// to a status report (for example pacs.002) instead of parsing free text.

public sealed record RejectionReason(
  string Code,
  IReadOnlyList<ValidationCheckType> FailedChecks)
{
  public const string ValidationFailedCode = "VALIDATION_FAILED";

  public static RejectionReason FromFailedChecks(
    IEnumerable<ValidationCheckType> failedChecks) =>
    new(ValidationFailedCode, failedChecks.Distinct().ToArray());

  // Stable, machine-readable text stored in the status event details.
  public string ToDetails() =>
    $"{Code}: {string.Join(", ", FailedChecks)}";
}