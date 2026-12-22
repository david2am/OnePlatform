namespace OnePlatform.Clearing.Shared.Application.Exceptions;

public class DependencyUnavailableException : Exception
{
    public DependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}