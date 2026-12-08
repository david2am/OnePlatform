namespace OnePlatform.Clearing.Payments.Domain.Enums;

public enum PaymentAgentRole
{
  DebtorAgent = 1,
  CreditorAgent = 2,
  IntermediaryAgent = 3 // TODO: consider when the business requires it
}