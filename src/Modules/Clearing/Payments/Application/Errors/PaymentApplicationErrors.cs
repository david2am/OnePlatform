using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Payments.Application.Errors;

public static class PaymentApplicationErrors
{
    public static readonly Error PaymentAlreadyExists =
        new("Payment.AlreadyExists",
            "This is a doubled payment and should be avoided.");

    public static Error CheckUnavailable(ValidationCheck type) => new(
        $"Payment.CheckUnavailable.{type}",
        $"The '{type}' check could not be completed.");

    public static readonly Error PaymentNotFound = new(
        "Payment.NotFound",
        "The requested payment was not found."
    );
}