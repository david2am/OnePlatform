using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

public interface IInstitutionMembershipProvider
{
    Task<bool> IsActiveMemberAsync(
        InstitutionId institutionId,
        CancellationToken ct
    );
}