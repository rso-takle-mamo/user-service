using Microsoft.EntityFrameworkCore;
using UserService.Api.Events;
using UserService.Api.Services.Interfaces;
using UserService.Database;

namespace UserService.Api.Services;

public class TransactionalEventPublisher(
    UserDbContext dbContext,
    IKafkaProducerService kafkaProducerService,
    ILogger<TransactionalEventPublisher> logger)
    : ITransactionalEventPublisher
{
    private readonly ILogger<TransactionalEventPublisher> _logger = logger;
    private readonly List<Func<Task>> _pendingEvents = [];

    public async Task PublishEventsAfterCommitAsync(Func<Task> operation, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                _pendingEvents.Clear();

                await operation();
                await transaction.CommitAsync(cancellationToken);

                foreach (var eventPublisher in _pendingEvents)
                {
                    await eventPublisher();
                }

                _pendingEvents.Clear();
            }
            catch
            {
                _pendingEvents.Clear();
                throw;
            }
        });
    }

    public async Task<T> PublishEventsAfterCommitAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken = default)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                _pendingEvents.Clear();

                var result = await operation();
                await transaction.CommitAsync(cancellationToken);

                foreach (var eventPublisher in _pendingEvents)
                {
                    await eventPublisher();
                }

                _pendingEvents.Clear();
                return result;
            }
            catch
            {
                _pendingEvents.Clear();
                throw;
            }
        });
    }

    public void AddUserEventToPending(BaseEvent userEvent)
    {
        _pendingEvents.Add(() => kafkaProducerService.PublishUserEventAsync(userEvent));
    }

    public void AddTenantEventToPending(BaseEvent tenantEvent)
    {
        _pendingEvents.Add(() => kafkaProducerService.PublishTenantEventAsync(tenantEvent));
    }

    public void AddProviderEventToPending(BaseEvent providerEvent)
    {
        _pendingEvents.Add(() => kafkaProducerService.PublishProviderEventAsync(providerEvent));
    }
}