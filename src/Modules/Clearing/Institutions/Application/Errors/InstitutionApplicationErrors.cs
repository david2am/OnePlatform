using OnePlatform.Clearing.Shared.Domain.Exceptions;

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
}