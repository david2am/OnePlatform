using OnePlatform.Clearing.Institutions.Domain.ValueObjects;
using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Payments.Domain.ValueObjects;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Domain.Entities;

public sealed class PaymentAgent : Entity<PaymentAgentId>
{
  public InstitutionId InstitutionId { get; private set; }
  public PaymentAgentRole Role { get; private set; }

  private PaymentAgent() : base (null!)
  {
    InstitutionId = null!;
  }
  private PaymentAgent(
    PaymentAgentId id,
    InstitutionId institutionId,
    PaymentAgentRole role
  )
    : base (id)
  {
    InstitutionId = institutionId;
    Role = role;
  }

  public static Result<PaymentAgent> Create(
    InstitutionId institutionId,
    PaymentAgentRole role
  )
  {
    if (institutionId is null)
      return Result.Failure<PaymentAgent>(
          PaymentAgentErrors.InvalidInstitutionId
      );

    if (!Enum.IsDefined(role))
      return Result.Failure<PaymentAgent>(
          PaymentAgentErrors.InvalidRole
      );

    var agent = new PaymentAgent(
      PaymentAgentId.New(),
      institutionId,
      role
    );

    return Result.Success(agent);
  }
}

public static class PaymentAgentErrors
{
  public static readonly Error InvalidInstitutionId = new(
    "PaymentAgents.InvalidInstitutionId",
    "Institution id is required.",
    ErrorType.Validation);

  public static readonly Error InvalidRole = new(
    "PaymentAgents.InvalidRole",
    "Role is required.",
    ErrorType.Validation);
}