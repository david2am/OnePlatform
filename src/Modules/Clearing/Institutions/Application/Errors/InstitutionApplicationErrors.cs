using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Institutions.Application.Errors;

public static class InstitutionApplicationErrors
{
    public static readonly Error InstitutionAlreadyExists =
        new("Account.AlreadyExists",
            "An institution already exists.");
}