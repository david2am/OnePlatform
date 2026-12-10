using System.Text.Json;

public static class OutboxJson
{
  public static readonly JsonSerializerOptions Options = new()
  {
    Converters = { new GuidIdJsonConverterFactory() }
  };
}