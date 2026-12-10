using System.Text.Json;
using System.Text.Json.Serialization;
using OnePlatform.Clearing.Shared.Domain.Entities;

namespace OnePlatform.Clearing.Shared.Infrastructure.Serialization;

public sealed class GuidIdJsonConverter<TId> : JsonConverter<TId>
  where TId : IGuidId<TId>
{
  public override TId Read(
    ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    => TId.FromGuid(reader.GetGuid());

  public override void Write(
    Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
    => writer.WriteStringValue(value.Value);
}