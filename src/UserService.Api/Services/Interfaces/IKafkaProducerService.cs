using UserService.Api.Events;

namespace UserService.Api.Services.Interfaces;

public interface IKafkaProducerService
{
    Task PublishUserEventAsync(BaseEvent userEvent, CancellationToken cancellationToken = default);
    Task PublishTenantEventAsync(BaseEvent tenantEvent, CancellationToken cancellationToken = default);
    Task PublishProviderEventAsync(BaseEvent providerEvent, CancellationToken cancellationToken = default);
}