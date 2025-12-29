using UserService.Api.Events;

namespace UserService.Api.Services.Interfaces;

public interface ITransactionalEventPublisher
{
    Task PublishEventsAfterCommitAsync(Func<Task> operation, CancellationToken cancellationToken = default);
    Task<T> PublishEventsAfterCommitAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default);
    void AddUserEventToPending(BaseEvent userEvent);
    void AddTenantEventToPending(BaseEvent tenantEvent);
    void AddProviderEventToPending(BaseEvent providerEvent);
}