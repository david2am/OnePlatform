using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record PartyAccountNumber
{
    public string Value { get; }

    private PartyAccountNumber(string value)
    {
        Value = value;
    }

    public static Result<PartyAccountNumber> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<PartyAccountNumber>(
                PartyAccountNumberErrors.Required);

        return Result.Success(
            new PartyAccountNumber(value.Trim()));
    }

    public override string ToString() => Value;
}

public static class PartyAccountNumberErrors
{
    public static readonly Error Required = new(
        "PartyAccountNumber.Required",
        "Party account number is required.");
}