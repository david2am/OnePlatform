namespace OnePlatform.Clearing.Payments.Domain.Enums;

public enum ValidationCheck
{
  // Schema = 1, TODO: validate ISO 20022 schema
  Duplicate = 2,
  Membership = 3,
  Account = 4
}