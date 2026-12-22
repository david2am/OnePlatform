
using OnePlatform.Clearing.Shared.Application.Exceptions;
namespace OnePlatform.Clearing.Payments.Application.Exceptions;

public sealed class PaymentDependencyUnavailableException
    : DependencyUnavailableException
{
    public PaymentDependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}