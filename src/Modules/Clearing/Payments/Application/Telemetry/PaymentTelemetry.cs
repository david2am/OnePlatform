using System.Diagnostics;

namespace OnePlatform.Clearing.Payments.Application.Telemetry;

public static class PaymentTelemetry
{
  public const string SourceName = "OnePlatform.Clearing.Payments";

  public static readonly ActivitySource ActivitySource = new (SourceName);
}