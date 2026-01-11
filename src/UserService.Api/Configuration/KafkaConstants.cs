using System.Text.Json;
using System.Text.Json.Serialization;
using Confluent.Kafka;

namespace UserService.Api.Configuration;

public static class KafkaConstants
{
    public static JsonSerializerOptions JsonSerializerOptions => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
}
