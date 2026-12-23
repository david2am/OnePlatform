using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Domain.ValueObjects;

public sealed record AccountNumber
{
    public string Value { get; }
    private const int MaxLength = 34;

    private AccountNumber(string value)
    {
        Value = value;
    }

    public static Result<AccountNumber> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<AccountNumber>(PartyAccountNumberErrors.Required);

        var trimmed = value.Trim();

        if (trimmed.Length > MaxLength)
            return Result.Failure<AccountNumber>(PartyAccountNumberErrors.TooLong);

        return Result.Success(new AccountNumber(trimmed));
    }

    public override string ToString() => Value;
}

public static class PartyAccountNumberErrors
{
    public static readonly Error Required = new(
        "AccountNumber.Required",
        "Party account number is required.",
        ErrorType.Validation);
    public static readonly Error TooLong = new(
        "AccountNumber.TooLong",
        "Party account number is too long.",
        ErrorType.Validation);
}