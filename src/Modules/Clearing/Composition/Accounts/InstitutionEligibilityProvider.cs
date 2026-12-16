using OnePlatform.Clearing.Accounts.Application.Abstractions;
using OnePlatform.Clearing.Institutions.Application;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Composition.Institutions;

public sealed class InstitutionEligibilityProvider
    : IInstitutionEligibilityProvider
{
    private readonly IInstitutionRepository _institutions;

    public InstitutionEligibilityProvider(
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
        var id = InstitutionId.FromGuid(institutionId.Value);
        var institution = await _institutions.GetByIdAsync(id, ct);

        if (institution is null)
            return InstitutionEligibility.NotFound;

        return institution.IsMember
            ? InstitutionEligibility.Eligible
            : InstitutionEligibility.NotEligible;
    }
}