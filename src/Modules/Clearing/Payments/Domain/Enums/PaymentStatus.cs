namespace OnePlatform.Clearing.Payments.Domain.Enums;

public enum PaymentStatus
{
  Pending = 1,
  Validated = 2,
  Rejected = 3,
  Settled = 4,
  Final = 5,
  Returned = 6
}

public enum ValidationOutcome
{
  Pass = 1,
  Fail = 2
}