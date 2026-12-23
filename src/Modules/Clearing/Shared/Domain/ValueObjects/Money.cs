using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Shared.Domain.ValueObjects;

public sealed record Money
{
    public long MinorUnits { get; }
    public Currency Currency { get; }

    private Money()
    {
        Currency = null!;
    }

    private Money(long minorUnits, Currency currency)
    {
        MinorUnits = minorUnits;
        Currency = currency;
    }

    public static Result<Money> Create(
        long minorUnits,
        Currency currency)
    {
      if (currency is null)
          return Result.Failure<Money>(
              MoneyErrors.CurrencyRequired);

      return Result.Success(
          new Money(minorUnits, currency));
    }

    public decimal ToMajorUnits()
    {
        decimal divisor = 1m;

        for (var i = 0; i < Currency.MinorUnitDigits; i++)
            divisor *= 10m;

        return MinorUnits / divisor;
    }
}

public static class MoneyErrors
{
  public static readonly Error CurrencyRequired = new(
    "MoneyErrors.CurrencyRequired",
    "Currency type is required.",
    ErrorType.Validation
  );
}