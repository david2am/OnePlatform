using OnePlatform.Clearing.Institutions.Domain.Entities;
using OnePlatform.Clearing.Institutions.Domain.ValueObjects;

namespace OnePlatform.Clearing.Institutions.Application;

public interface IInstitutionRepository
{
  Task AddAsync(
    Institution institution,
    CancellationToken ct
  );

  Task<Institution?> GetByIdAsync(
    InstitutionId id,
    CancellationToken ct
  );

  Task<Institution?> GetByRoutingNumberAsync(
    RoutingNumber routingNumber,
    CancellationToken ct
  );

  Task<bool> IsActiveMemberAsync(
    InstitutionId id,
    CancellationToken ct);

  Task<bool> ExistsByRoutingNumberAsync(
    RoutingNumber routingNumber,
    CancellationToken ct
  );
}