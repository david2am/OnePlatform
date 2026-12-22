using OnePlatform.Clearing.Shared.Application.Exceptions;

namespace OnePlatform.Clearing.Institutions.Application.Exceptions;

public sealed class InstitutionDependencyUnavailableException
    : DependencyUnavailableException
{
    public InstitutionDependencyUnavailableException(
        string message,
        Exception? innerException = null)
        : base(message, innerException)
    {
    }
}