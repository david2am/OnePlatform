using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Converters;

public sealed class NameConverter : ValueConverter<Name, string>
{
    public NameConverter()
        : base(
            Name => Name.Value,
            value => Name.Create(value).Value)
    {
    }
}