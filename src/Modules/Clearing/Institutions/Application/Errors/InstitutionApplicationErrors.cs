using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Institutions.Application.Errors;

public static class InstitutionApplicationErrors
{
    public static readonly Error InstitutionAlreadyExists =
    new("Institution.AlreadyExists",
        "An institution with this routing number already exists.",
        ErrorType.Conflict);

    public static readonly Error InstitutionShouldExists =
    new("Institution.NotFound",
        "The institution was not found.",
        ErrorType.NotFound);

    public static Error InstitutionNotFound(string routingNumber) =>
    new(
        "Institution.NotFound",
        $"The institution with routing number {routingNumber} was not found.",
        ErrorType.NotFound
    );

    public static Error InstitutionNotFoundById(Guid id) =>
    new(
        "Institution.NotFound",
        $"The institution with ID {id} was not found.",
        ErrorType.NotFound
    );

    public static readonly Error DependencyUnavailable = new(
        "Institution.DependencyUnavailable",
        "A required dependency is temporarily unavailable. Please try again later.",
        ErrorType.DependencyUnavailable
    );

    public static readonly Error UnexpectedError =
        new(
            "Institution.UnexpectedError",
            "An unexpected error occurred while processing the institution request.");
}