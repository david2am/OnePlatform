using System.Text.Json;
using System.Text.Json.Serialization;
using OnePlatform.Clearing.Shared.Domain.Entities;
using OnePlatform.Clearing.Shared.Infrastructure.Serialization;

public sealed class GuidIdJsonConverterFactory : JsonConverterFactory
{
  public override bool CanConvert(Type typeToConvert) =>
    typeToConvert.GetInterfaces().Any(i =>
      i.IsGenericType
      && i.GetGenericTypeDefinition() == typeof(IGuidId<>)
      && i.GetGenericArguments()[0] == typeToConvert);

  public override JsonConverter CreateConverter(
    Type typeToConvert, JsonSerializerOptions options) =>
    (JsonConverter)Activator.CreateInstance(
      typeof(GuidIdJsonConverter<>).MakeGenericType(typeToConvert))!;
}