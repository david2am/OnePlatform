using System.Diagnostics;

namespace OnePlatform.Clearing.Payments.Application.Telemetry;

public static class PaymentTelemetry
{
    public const string SourceName = "OnePlatform.Clearing.Payments";
    public static readonly ActivitySource ActivitySource = new(SourceName);

    public static class Activities
    {
        public const string GetPaymentById = "GetPaymentById";
        public const string ReceivePayment = "ReceivePayment";
    }

    public static class Tags
    {
        public const string Operation = "oneplatform.payment.operation";
        public const string Result = "oneplatform.payment.result";
        public const string DuplicateSource = "oneplatform.payment.duplicate.source";
        public const string Validations = "oneplatform.payment.validation.checks.configured";
        public const string Status = "oneplatform.payment.status";
    }

    public static class Results
    {
        public const string Success = "success";
        public const string Duplicate = "duplicate";
        public const string InvalidDomain = "invalid_domain";
        public const string InvalidId = "invalid_id";
        public const string NotFound = "not_found";
        public const string ValidationFailed = "validation_failed";
    }
}