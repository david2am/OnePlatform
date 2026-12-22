using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Accounts.Domain.Entities;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Accounts.Domain.ValueObjects;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Infrastructure.Persistence.SqlServer;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Accounts.Infrastructure.Persistence.SqlServer;

internal sealed class AccountRepository : IAccountRepository
{
    private readonly ClearingDbContext _context;

    public AccountRepository(ClearingDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Account account, CancellationToken ct)
    {
        try
        {
            await _context.Accounts.AddAsync(account, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw CreateDependencyUnavailableException(ex);
        }
    }

    public async Task<Account?> GetByIdAsync(
        AccountId id,
        CancellationToken ct)
    {
        try
        {
            return await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == id, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw CreateDependencyUnavailableException(ex);
        }
    }

    public async Task<bool> ExistsAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken ct)
    {
        try
        {
            return await _context.Accounts.AnyAsync(
                account =>
                    account.InstitutionId == institutionId &&
                    account.Currency == currency,
                ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw CreateDependencyUnavailableException(ex);
        }
    }

    public async Task<IReadOnlyList<Account>> GetByInstitutionIdAsync(
        InstitutionId institutionId,
        CancellationToken ct)
    {
        try
        {
            return await _context.Accounts
                .AsNoTracking()
                .Where(a => a.InstitutionId == institutionId)
                .OrderBy(a => a.Currency)
                .ToListAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw CreateDependencyUnavailableException(ex);
        }
    }

    public async Task<AccountStatus?> GetStatusAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken ct)
    {
        try
        {
            return await _context.Accounts
                .Where(a =>
                    a.InstitutionId == institutionId &&
                    a.Currency == currency)
                .Select(a => (AccountStatus?)a.Status)
                .SingleOrDefaultAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw CreateDependencyUnavailableException(ex);
        }
    }

    private static AccountDependencyUnavailableException
        CreateDependencyUnavailableException(SqlException ex)
    {
        return new AccountDependencyUnavailableException(
            "The account database is temporarily unavailable.",
            ex);
    }
}