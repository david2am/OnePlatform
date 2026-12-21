
namespace OnePlatform.Clearing.Payments.Application.Exceptions;

/// <summary>
/// Indicates that a payment dependency could not be reached or
/// could not complete the requested operation.
/// </summary>
public sealed class PaymentDependencyUnavailableException : Exception
{
    public PaymentDependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}