using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Shared.Application.Abstractions;
using OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer;

namespace OnePlatform.Clearing.Infrastructure.Persistence;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly ClearingDbContext _context;

    public UnitOfWork(ClearingDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            return await _context.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            var translated =
                SqlServerExceptionTranslator.Translate(ex);

            if (translated is not null)
                throw translated;

            throw;
        }
    }
}