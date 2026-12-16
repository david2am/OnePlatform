using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Application.Abstractions;

public interface IInstitutionMembershipProvider
{
    Task<bool> IsActiveMemberAsync(
        InstitutionId institutionId,
        CancellationToken ct
    );
}