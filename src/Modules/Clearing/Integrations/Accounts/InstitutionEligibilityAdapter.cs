
using Microsoft.Data.SqlClient;

using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Accounts.Application.Exceptions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Integrations.Accounts;

public sealed class InstitutionEligibilityAdapter
    : IInstitutionEligibilityProvider
{
    private readonly IInstitutionRepository _institutions;

    public InstitutionEligibilityAdapter(
        IInstitutionRepository institutions
    )
    {
        _institutions = institutions;
    }

    public async Task<InstitutionEligibility> GetEligibilityAsync(
        InstitutionId institutionId,
        CancellationToken ct
    )
    {
        try
        {
            var id = InstitutionId.FromGuid(institutionId.Value);

            var institution = await _institutions.GetByIdAsync(id, ct);

            if (institution is null)
                return InstitutionEligibility.NotFound;

            return institution.IsMember
                ? InstitutionEligibility.Eligible
                : InstitutionEligibility.NotEligible;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (SqlException ex)
        {
            throw new AccountDependencyUnavailableException(
                "The institution repository is temporarily unavailable.",
                ex);
        }
    }
}
