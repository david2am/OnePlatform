
using System.Diagnostics;

namespace OnePlatform.Clearing.Accounts.Application.Telemetry;

public static class AccountTelemetry
{
    public const string SourceName = "OnePlatform.Clearing.Accounts";

    public static readonly ActivitySource ActivitySource = new(SourceName);

    public static class Activities
    {
        public const string OpenAccount = "OpenAccount";
        public const string ChangeAccountStatus = "ChangeAccountStatus";
        public const string GetAccountsByInstitutionId =
            "GetAccountsByInstitutionId";
        public const string GetAccountById = "GetAccountById";
    }

    public static class Tags
    {
        public const string Operation = "oneplatform.account.operation";
        public const string Result = "oneplatform.account.result";
        public const string DuplicateSource = "oneplatform.account.duplicate.source";
        public const string Validations = "oneplatform.account.validation.checks.configured";
        public const string Status = "oneplatform.account.status";
        public const string AccountsCount = "oneplatform.account.accounts.count";
    }

    public static class Results
    {
        public const string Success = "success";
        public const string Duplicate = "duplicate";
        public const string InvalidDomain = "invalid_domain";
        public const string InvalidId = "invalid_id";
        public const string NotFound = "not_found";
        public const string ValidationFailed = "validation_failed";
        public const string DependencyUnavailable = "dependency_unavailable";
        public const string UnexpectedError = "unexpected_error";
    }

    public static class DuplicateSources
    {
        public const string PreCheck = "pre_check";
        public const string UniqueConstraint = "unique_constraint";
    }
}
