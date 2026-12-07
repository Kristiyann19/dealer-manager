using System.Text.Json;
using System.Text.Json.Serialization;

namespace DealerManager.Application.Dtos.DomainValidations
{
    // Error codes are response values; their concrete enum type is known only on the server.
    public sealed class DomainErrorCodeJsonConverter : JsonConverter<Enum>
    {
        public override Enum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            => throw new NotSupportedException("Domain error codes cannot be deserialized without a concrete enum type.");

        public override void Write(Utf8JsonWriter writer, Enum value, JsonSerializerOptions options)
            => writer.WriteStringValue(value.ToString());
    }
}
