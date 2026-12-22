namespace OnePlatform.Clearing.Accounts.Application.Exceptions;

public sealed class AccountDependencyUnavailableException : Exception
{
    public AccountDependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}