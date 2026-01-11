using Confluent.Kafka;
using Microsoft.Extensions.Options;
using System.Text.Json;
using UserService.Api.Configuration;
using UserService.Api.Events;
using UserService.Api.Services.Interfaces;

namespace UserService.Api.Services;

public class KafkaProducerService : IKafkaProducerService, IDisposable
{
    private readonly KafkaSettings _kafkaSettings;
    private readonly IProducer<Null, string> _producer;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(
        IOptions<KafkaSettings> kafkaSettings,
        ILogger<KafkaProducerService> logger)
    {
        _kafkaSettings = kafkaSettings.Value;
        _logger = logger;

        var producerConfig = new ProducerConfig
        {
            BootstrapServers = _kafkaSettings.BootstrapServers,
            ClientId = _kafkaSettings.ClientId,
            Acks = ParseAcks(_kafkaSettings.Acks),
            EnableIdempotence = _kafkaSettings.EnableIdempotence,
            MessageTimeoutMs = _kafkaSettings.MessageTimeoutMs,
            RequestTimeoutMs = _kafkaSettings.RequestTimeoutMs
        };

        if (!string.IsNullOrEmpty(_kafkaSettings.SaslPassword))
        {
            producerConfig.SecurityProtocol = ParseSecurityProtocol(_kafkaSettings.SecurityProtocol);
            producerConfig.SaslMechanism = ParseSaslMechanism(_kafkaSettings.SaslMechanism);
            producerConfig.SaslUsername = _kafkaSettings.SaslUsername;
            producerConfig.SaslPassword = _kafkaSettings.SaslPassword;
        }

        _producer = new ProducerBuilder<Null, string>(producerConfig).Build();
    }

    private static Acks? ParseAcks(string acksValue)
    {
        return acksValue.ToLowerInvariant() switch
        {
            "all" => Acks.All,
            "0" => Acks.None,
            "1" => Acks.Leader,
            _ => Acks.All
        };
    }

    public async Task PublishUserEventAsync(BaseEvent userEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new Message<Null, string>
            {
                Value = JsonSerializer.Serialize(userEvent, userEvent.GetType(), KafkaConstants.JsonSerializerOptions)
            };

            var deliveryResult = await _producer.ProduceAsync(
                _kafkaSettings.UserEventsTopic,
                message,
                cancellationToken);

            _logger.LogInformation(
                "User event {EventType} published to topic {Topic} partition {Partition} at offset {Offset} [EventId: {EventId}, UserId: {UserId}]",
                userEvent.EventType,
                _kafkaSettings.UserEventsTopic,
                deliveryResult.Partition,
                deliveryResult.Offset,
                userEvent.EventId,
                userEvent switch
                {
                    Events.User.UserEvent userEvt => userEvt.UserId.ToString(),
                    _ => "N/A"
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish user event {EventType} [EventId: {EventId}]", userEvent.EventType, userEvent.EventId);
            throw;
        }
    }

    public async Task PublishTenantEventAsync(BaseEvent tenantEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new Message<Null, string>
            {
                Value = JsonSerializer.Serialize(tenantEvent, tenantEvent.GetType(), KafkaConstants.JsonSerializerOptions)
            };

            var deliveryResult = await _producer.ProduceAsync(
                _kafkaSettings.TenantEventsTopic,
                message,
                cancellationToken);

            _logger.LogInformation(
                "Tenant event {EventType} published to topic {Topic} partition {Partition} at offset {Offset} [EventId: {EventId}, TenantId: {TenantId}]",
                tenantEvent.EventType,
                _kafkaSettings.TenantEventsTopic,
                deliveryResult.Partition,
                deliveryResult.Offset,
                tenantEvent.EventId,
                tenantEvent switch
                {
                    Events.Tenant.TenantEvent tenantEvt => tenantEvt.TenantId.ToString(),
                    _ => "N/A"
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish tenant event {EventType} [EventId: {EventId}]", tenantEvent.EventType, tenantEvent.EventId);
            throw;
        }
    }

    public async Task PublishProviderEventAsync(BaseEvent providerEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new Message<Null, string>
            {
                Value = JsonSerializer.Serialize(providerEvent, providerEvent.GetType(), KafkaConstants.JsonSerializerOptions)
            };

            var deliveryResult = await _producer.ProduceAsync(
                _kafkaSettings.ProviderEventsTopic,
                message,
                cancellationToken);

            _logger.LogInformation(
                "Provider event {EventType} published to topic {Topic} partition {Partition} at offset {Offset} [EventId: {EventId}, ProviderId: {ProviderId}]",
                providerEvent.EventType,
                _kafkaSettings.ProviderEventsTopic,
                deliveryResult.Partition,
                deliveryResult.Offset,
                providerEvent.EventId,
                providerEvent switch
                {
                    Events.User.ProviderCreatedEvent providerEvt => providerEvt.UserId.ToString(),
                    _ => "N/A"
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to publish provider event {EventType} [EventId: {EventId}]", providerEvent.EventType, providerEvent.EventId);
            throw;
        }
    }

    public void Dispose()
    {
        _producer?.Dispose();
    }

    private static SecurityProtocol ParseSecurityProtocol(string protocol)
        => Enum.TryParse<SecurityProtocol>(protocol, out var parsed)
            ? parsed
            : SecurityProtocol.SaslSsl;

    private static SaslMechanism ParseSaslMechanism(string mechanism)
        => Enum.TryParse<SaslMechanism>(mechanism, out var parsed)
            ? parsed
            : SaslMechanism.Plain;
}