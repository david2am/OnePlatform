using OnePlatform.Clearing.Shared.Domain.Results;

namespace OnePlatform.Clearing.Accounts.Application.Errors;

public static class AccountApplicationErrors
{
    public static readonly Error AccountAlreadyExists = new(
        "Account.AlreadyExists",
        "An account already exists for this institution and currency.",
        ErrorType.Conflict);

    public static readonly Error AccountNotFound = new(
        "Account.NotFound",
        "The account doesn't exist.",
        ErrorType.NotFound);

    public static Error AccountNotFoundById(Guid id) =>
        new(
            "Account.NotFound",
            $"The account with ID {id} was not found.",
            ErrorType.NotFound);

    public static readonly Error InvalidStatus = new(
        "Account.InvalidStatus",
        "Invalid account status transition.",
        ErrorType.Conflict);

    public static readonly Error InstitutionNotFound = new(
        "Account.InstitutionNotFound",
        "The associated institution does not exist.",
        ErrorType.NotFound);

    public static readonly Error InstitutionNotEligible = new(
        "Account.InstitutionNotEligible",
        "The institution is not eligible to open accounts.",
        ErrorType.Conflict);

    public static readonly Error AccountClosureUnavailable = new(
        "Account.ClosureUnavailable",
        "Account closure is temporarily unavailable.",
        ErrorType.Conflict);

    public static readonly Error DependencyUnavailable = new(
        "Account.DependencyUnavailable",
        "A required dependency is temporarily unavailable. Please try again later.",
        ErrorType.DependencyUnavailable);
}