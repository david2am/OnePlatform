using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Infrastructure.Persistence.SqlServer.Converters;

public sealed class AccountNumberConverter : ValueConverter<AccountNumber, string>
{
    public AccountNumberConverter()
        : base(
            partyAccountNumber => partyAccountNumber.Value,
            value => AccountNumber.Create(value).Value)
    {
    }
}