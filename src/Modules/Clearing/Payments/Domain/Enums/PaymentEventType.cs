namespace OnePlatform.Clearing.Payments.Domain.Enums;

public enum PaymentEventType
{
  Received = 1,
  Validated = 2,
  Rejected = 3,
  Settled = 4,
  Final = 5,
  Delivered = 6,
  Returned = 7
}