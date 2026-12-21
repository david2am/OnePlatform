
using Microsoft.Data.SqlClient;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application.Abstractions;
using OnePlatform.Clearing.Payments.Application.Exceptions;

namespace OnePlatform.Clearing.Integrations.Payments;

public sealed class InstitutionMembershipAdapter
    : IInstitutionMembershipProvider
{
    private readonly IInstitutionRepository _institutions;

    public InstitutionMembershipAdapter(
        IInstitutionRepository institutions)
    {
        _institutions = institutions;
    }

    public async Task<bool> IsActiveMemberAsync(
        InstitutionId institutionId,
        CancellationToken ct)
    {
        try
        {
            return await _institutions.IsActiveMemberAsync(
                institutionId,
                ct);
        }
        catch (SqlException ex)
        {
            throw new PaymentDependencyUnavailableException(
                "Institution membership dependency is unavailable.",
                ex);
        }
    }
}
