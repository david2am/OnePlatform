using OnePlatform.Clearing.Shared.Application.Exceptions;

namespace OnePlatform.Clearing.Accounts.Application.Exceptions;

public sealed class AccountDependencyUnavailableException
    : DependencyUnavailableException
{
    public AccountDependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}