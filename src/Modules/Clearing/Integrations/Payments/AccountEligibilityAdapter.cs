using Microsoft.Data.SqlClient;
using OnePlatform.Clearing.Accounts.Application;
using OnePlatform.Clearing.Accounts.Domain.Enums;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Application.Exceptions;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Integrations.Payments;
public sealed class AccountEligibilityAdapter
    : IAccountEligibilityProvider
{
    private readonly IAccountRepository _accounts;

    public AccountEligibilityAdapter(IAccountRepository accounts)
    {
        _accounts = accounts;
    }

    public async Task<bool> IsEligibleAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken ct)
    {
        try
        {
            var status = await _accounts.GetStatusAsync(
                institutionId,
                currency,
                ct);

            return status == AccountStatus.Active;
        }
        catch (SqlException ex)
        {
            throw new PaymentDependencyUnavailableException(
                "Account eligibility dependency is unavailable.",
                ex);
        }
    }
}