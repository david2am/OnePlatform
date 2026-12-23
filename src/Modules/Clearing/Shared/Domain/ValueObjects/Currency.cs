using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Shared.Domain.ValueObjects;

public sealed record Currency
{
    public string Code { get; }
    public int MinorUnitDigits { get; }

    private Currency(string code, int minorUnitDigits)
    {
        Code = code;
        MinorUnitDigits = minorUnitDigits;
    }

    public static Result<Currency> Create(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalized)
            || normalized.Length != 3
            || !normalized.All(c => c is >= 'A' and <= 'Z'))
        {
            return Result.Failure<Currency>(
                CurrencyErrors.InvalidCode);
        }

        var digits = normalized switch
        {
            "USD" or "EUR" or "GBP" or "COP" => 2,
            "JPY" => 0,
            "KWD" => 3,
            _ => -1
        };

        if (digits < 0)
            return Result.Failure<Currency>(
                CurrencyErrors.UnsupportedCurrency);

        return Result.Success(new Currency(normalized, digits));
    }
}

public static class CurrencyErrors
{
  public static readonly Error InvalidCode = new(
    "CurrencyErrors.InvalidCode",
    "Currency must be a 3-letter ISO code, for example USD.",
    ErrorType.Validation
  );

  public static readonly Error UnsupportedCurrency = new(
    "Currency.Unsupported",
    "The specified currency is not supported.",
    ErrorType.Validation);
}