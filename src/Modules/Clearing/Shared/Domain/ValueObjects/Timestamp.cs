using System.Globalization;
using System.Text.RegularExpressions;
using OnePlatform.Clearing.Shared.Domain.Results;

public sealed record Timestamp
{
  public DateTimeOffset Value { get; }

  private Timestamp(DateTimeOffset value) => Value = value;

  // For raw text (the API boundary).
  public static Result<Timestamp> Create(
    string? raw,
    string fieldName
  )
  {
    if (string.IsNullOrWhiteSpace(raw))
      return Result.Failure<Timestamp>(
        TimestampErrors.Required(fieldName));

    if (!DateTimeOffset.TryParse(
          raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
      return Result.Failure<Timestamp>(
        TimestampErrors.InvalidFormat(fieldName));

    if (!HasExplicitOffset(raw))
      return Result.Failure<Timestamp>(
        TimestampErrors.OffsetMissing(fieldName));

    return Create(value);
  }

  // For code that already has a typed value (tests, internal use).
  public static Result<Timestamp> Create(DateTimeOffset value)
  {
    if (value == default)
      return Result.Failure<Timestamp>(TimestampErrors.Required("timestamp"));

    return Result.Success(new Timestamp(value.ToUniversalTime()));
  }

  public static implicit operator DateTimeOffset(Timestamp timestamp)
  => timestamp.Value;

  private static bool HasExplicitOffset(string raw) =>
    raw.EndsWith('Z') || raw.EndsWith('z') ||
    Regex.IsMatch(raw, @"[+-]\d{2}:\d{2}$");
}

public static class TimestampErrors
{
  public static Error Required(string fieldName) => new(
    "Iso20022.DateTime.Required",
    $"The field '{fieldName}' is required.",
    ErrorType.Validation);

  public static Error InvalidFormat(string fieldName) => new(
    "Iso20022.DateTime.InvalidFormat",
    $"The field '{fieldName}' is not a valid ISO 8601 date-time.",
    ErrorType.Validation);

  public static Error OffsetMissing(string fieldName) => new(
    "Iso20022.DateTime.OffsetMissing",
    $"The field '{fieldName}' must include a timezone ('Z' or '+hh:mm').",
    ErrorType.Validation);
}