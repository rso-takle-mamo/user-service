namespace UserService.Api.Configuration;

public class KafkaSettings
{
    public const string SectionName = "Kafka";

    public string BootstrapServers { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string UserEventsTopic { get; set; } = string.Empty;
    public string TenantEventsTopic { get; set; } = string.Empty;
    public string ProviderEventsTopic { get; set; } = string.Empty;

    // Producer settings (with defaults)
    public string Acks { get; set; } = "all";
    public bool EnableIdempotence { get; set; } = true;
    public int MessageTimeoutMs { get; set; } = 5000;
    public int RequestTimeoutMs { get; set; } = 3000;
}