using OnePlatform.Clearing.Payments.Domain.Enums;

namespace OnePlatform.Api.Payments;

public sealed record PaymentAgentRequest(
    Guid InstitutionId,
    PaymentAgentRole Role
);