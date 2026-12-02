using OnePlatform.Clearing.Shared.Domain.Exceptions;

namespace OnePlatform.Clearing.Accounts.Application.Errors;

public static class AccountApplicationErrors
{
    public static readonly Error AccountAlreadyExists =
        new("Account.AlreadyExists",
            "An account already exists for this institution and currency.");

    public static readonly Error InstitutionNotFound =
        new("Account.InstitutionNotFound",
            "The associated institution does not exist.");

    public static readonly Error InstitutionNotEligible =
        new("Account.InstitutionNotEligible",
            "The institution is not eligible to open accounts.");
}