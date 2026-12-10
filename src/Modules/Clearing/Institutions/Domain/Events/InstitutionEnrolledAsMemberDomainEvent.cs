using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.DomainEvents;

namespace OnePlatform.Clearing.Institutions.Domain.Events;

public sealed record InstitutionEnrolledAsMemberDomainEvent(
  InstitutionId InstitutionId,
  DateTimeOffset OccurredAt
) : DomainEvent(OccurredAt);