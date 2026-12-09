using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer;

namespace OnePlatform.Clearing.Accounts.Infrastructure.Persistence.SqlServer;

internal sealed class AccountRepository : IAccountRepository
{
  private readonly ClearingDbContext _context;

  public AccountRepository(ClearingDbContext context)
  {
    _context = context;
  }

  public async Task AddAsync(
    Account account,
    CancellationToken ct
  )
  {
    await _context.Accounts.AddAsync(account, ct);
  }

  public async Task<Account?> GetByIdAsync(
    AccountId id,
    CancellationToken ct
  ) => await _context.Accounts
        .FirstOrDefaultAsync(a => a.Id == id, ct);

  public async Task<bool> ExistsAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken ct
  ) => await _context.Accounts
        .AnyAsync(
            account =>
                account.InstitutionId == institutionId &&
                account.Currency == currency,
            ct
        );

  public async Task<IReadOnlyList<Account>> GetByInstitutionIdAsync(
    InstitutionId institutionId,
    CancellationToken ct
  ) =>
    await _context.Accounts
      .AsNoTracking()
      .Where(a => a.InstitutionId == institutionId)
      .OrderBy(a => a.Currency)
      .ToListAsync(ct);

  public async Task<AccountStatus?> GetStatusAsync(
    InstitutionId institutionId,
    Currency currency,
    CancellationToken ct
)
{
    return await _context.Accounts
        .Where(a =>
            a.InstitutionId == institutionId &&
            a.Currency == currency)
        .Select(a => (AccountStatus?)a.Status)
        .SingleOrDefaultAsync(ct);
}
}