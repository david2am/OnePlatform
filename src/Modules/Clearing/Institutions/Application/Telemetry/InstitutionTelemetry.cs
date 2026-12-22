using System.Diagnostics;

namespace OnePlatform.Clearing.Institutions.Application.Telemetry;

public static class InstitutionTelemetry
{
    public const string SourceName = "OnePlatform.Clearing.Institutions";

    public static readonly ActivitySource ActivitySource = new(SourceName);

    public static class Activities
    {
        public const string RegisterInstitution = "RegisterInstitution";
        public const string EnrollInstitutionAsMember = "EnrollInstitutionAsMember";
        public const string GetInstitutionByRoutingNumber = "GetInstitutionByRoutingNumber";
    }

    public static class Tags
    {
        public const string Operation = "oneplatform.institution.operation";
        public const string Result = "oneplatform.institution.result";
        public const string DuplicateSource = "oneplatform.institution.duplicate.source";
        public const string IsMember = "oneplatform.institution.is_member";
    }

    public static class Results
    {
        public const string Success = "success";
        public const string Duplicate = "duplicate";
        public const string InvalidDomain = "invalid_domain";
        public const string DependencyUnavailable = "dependency_unavailable";
        public const string UnexpectedError = "unexpected_error";
        public const string NotFound = "not_found";
    }

    public static class DuplicateSources
    {
        public const string PreCheck = "pre_check";
        public const string UniqueConstraint = "unique_constraint";
    }
}