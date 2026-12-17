
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Application.Abstractions;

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

    public Task<bool> IsActiveMemberAsync(
        InstitutionId institutionId,
        CancellationToken ct)
    {
        return _institutions.IsActiveMemberAsync(
            institutionId,
            ct
        );
    }
}
