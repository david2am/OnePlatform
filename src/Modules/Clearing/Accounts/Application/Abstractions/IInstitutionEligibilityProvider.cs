using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Accounts.Application.Abstractions;

public enum InstitutionEligibility
{
    NotFound,
    NotEligible,
    Eligible
}

public interface IInstitutionEligibilityProvider
{
    Task<InstitutionEligibility> GetEligibilityAsync(
        InstitutionId institutionId,
        CancellationToken ct
    );
}