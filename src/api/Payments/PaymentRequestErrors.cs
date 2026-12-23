using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Api.Payments;

public static class PaymentRequestErrors
{
    public static readonly Error PaymentAgentRequired = new(
        "PaymentRequest.PaymentAgentRequired",
        "PaymentAgents are required.",
        ErrorType.Validation);

    public static readonly Error InvalidPaymentAgent = new(
        "PaymentRequest.InvalidPaymentAgent",
        "An agent cannot be null.",
        ErrorType.Validation);

    public static readonly Error InvalidPaymentAgentRole = new(
        "PaymentRequest.InvalidPaymentAgentRole",
        "The agent role is invalid.",
        ErrorType.Validation);
}