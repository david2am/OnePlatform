using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record PartyAccountNumber
{
    public string Value { get; }
    private const int MaxLength = 34;

    private PartyAccountNumber(string value)
    {
        Value = value;
    }

    public static Result<PartyAccountNumber> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<PartyAccountNumber>(PartyAccountNumberErrors.Required);

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
            return Result.Failure<PartyAccountNumber>(PartyAccountNumberErrors.TooLong);

        return Result.Success(new PartyAccountNumber(trimmed));
    }

    public override string ToString() => Value;
}

public static class PartyAccountNumberErrors
{
    public static readonly Error Required = new(
        "PartyAccountNumber.Required",
        "Party account number is required.");
    public static readonly Error TooLong = new(
        "PartyAccountNumber.TooLong",
        "Party account number is too long.");
}