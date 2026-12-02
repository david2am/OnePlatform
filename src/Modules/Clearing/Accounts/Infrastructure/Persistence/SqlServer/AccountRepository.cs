using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer;

namespace OnePlatform.Clearing.Accounts.Infrastructure.Persistence.SqlServer;

internal class AccountRepository : IAccountRepository
{
  private const string UniqueAccountIndex =
        "UX_Accounts_InstitutionId_Currency";
  private readonly ClearingDbContext _context;

  public AccountRepository(ClearingDbContext context)
  {
    _context = context;
  }

  public async Task AddAsync(Account account, CancellationToken ct)
  {
    await _context.Accounts.AddAsync(account, ct);
    try
    {
        await _context.SaveChangesAsync(ct);
    }
    catch (DbUpdateException ex)
      when (IsAccountUniquenessViolation(ex))
    {
      throw new PersistenceConflictException(
          UniqueAccountIndex,
          ex
      );
    }
  }

  public async Task<Account?> GetByIdAsync(
    AccountId id,
    CancellationToken ct
  ) => await _context.Accounts
        .AsNoTracking()
        .FirstOrDefaultAsync(a => a.Id == id, ct);

  public async Task<bool> ExistsAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken cancellationToken
  ) => await _context.Accounts
        .AnyAsync(
            account =>
                account.InstitutionId == institutionId &&
                account.Currency == currency,
            cancellationToken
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

  private static bool IsAccountUniquenessViolation(
        DbUpdateException exception
  ) => exception.InnerException is SqlException sqlException
      && sqlException.Number is 2601 or 2627
      && sqlException.Message.Contains(
          UniqueAccountIndex,
          StringComparison.OrdinalIgnoreCase
      );
}