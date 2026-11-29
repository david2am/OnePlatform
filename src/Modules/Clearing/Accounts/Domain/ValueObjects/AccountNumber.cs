using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Accounts.Domain.ValueObjects;

public sealed record AccountNumber
{
    private const int MaxLength = 17;

    public string Value { get; }

    private AccountNumber(string value)
    {
        Value = value;
    }

    public static Result<AccountNumber> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result.Failure<AccountNumber>(AccountNumberErrors.Required);

        if (!IsValid(value))
            return Result.Failure<AccountNumber>(AccountNumberErrors.Invalid);

        return Result.Success(new AccountNumber(value));
    }

    private static bool IsValid(string value) =>
        value.Length <= MaxLength
        && value.All(char.IsAsciiDigit);
}

public static class AccountNumberErrors
{
    public static readonly Error Required = new(
        "AccountNumber.Required",
        "Account number is required.");

    public static readonly Error Invalid = new(
        "AccountNumber.Invalid",
        "Account number must contain 1 to 17 digits.");
}