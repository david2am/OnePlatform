using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Payments.Application.Errors;

public static class PaymentApplicationErrors
{
    public static readonly Error PaymentAlreadyExists =
        new("Payment.AlreadyExists",
            "This is a doubled payment and should be avoided.");
}