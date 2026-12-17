using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.ValueObjects;

namespace OnePlatform.Clearing.Payments.Application.Abstractions;

public interface IAccountEligibilityProvider
{
    Task<bool> IsEligibleAsync(
        InstitutionId institutionId,
        Currency currency,
        CancellationToken ct
    );
}