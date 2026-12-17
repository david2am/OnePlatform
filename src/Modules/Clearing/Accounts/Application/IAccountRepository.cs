using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Accounts.Application;

public interface IAccountRepository
{
  Task AddAsync(
    Account account,
    CancellationToken ct
  );

  Task<Account?> GetByIdAsync(
    AccountId Id,
    CancellationToken ct
  );

  Task<bool> ExistsAsync(
      InstitutionId institutionId,
      Currency currency,
      CancellationToken cancellationToken
  );

  Task<IReadOnlyList<Account>> GetByInstitutionIdAsync(
    InstitutionId institutionId,
    CancellationToken ct
  );

  Task<AccountStatus?> GetStatusAsync(
    InstitutionId institutionId,
    Currency currency,
    CancellationToken ct
  );
}