using OnePlatform.Clearing.Payments.Domain.Enums;
using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Payments.Application.Errors;

public static class PaymentApplicationErrors
{
    public static readonly Error PaymentAlreadyExists =
        new("Payment.AlreadyExists",
            "This is a doubled payment and should be avoided.");

    public static Error CheckUnavailable(ValidationCheck type, string? detail = null) => new(
        $"Payment.CheckUnavailable.{type}",
        detail is null
            ? $"The '{type}' check could not be completed."
            : $"The '{type}' check could not be completed. {detail}");
}