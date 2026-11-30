using FiapGames.Contracts;
using FiapGames.SqsBridge.Application;
using FiapGames.SqsBridge.Contracts;
using MassTransit;

namespace FiapGames.SqsBridge.Consumers;

// Pure forwarders: no business logic, no state, no database. A redelivered event is
// harmless — notifications-function deduplicates on its own keys — so the bridge does
// not need an inbox. If SQS is unreachable the exception propagates, MassTransit
// retries, and finally parks the message in the _error queue instead of losing it.

public sealed class UserCreatedBridgeConsumer : IConsumer<UserCreatedEvent>
{
    private readonly IQueueSender _queue;
    private readonly ILogger<UserCreatedBridgeConsumer> _logger;

    public UserCreatedBridgeConsumer(IQueueSender queue, ILogger<UserCreatedBridgeConsumer> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserCreatedEvent> context)
    {
        await _queue.SendAsync(BridgeMessage.Serialize(BridgeMessage.UserCreated, context.Message), context.CancellationToken);
        _logger.LogInformation("Forwarded {EventType} for user {UserId} to SQS", BridgeMessage.UserCreated, context.Message.UserId);
    }
}

public sealed class PaymentProcessedBridgeConsumer : IConsumer<PaymentProcessedEvent>
{
    private readonly IQueueSender _queue;
    private readonly ILogger<PaymentProcessedBridgeConsumer> _logger;

    public PaymentProcessedBridgeConsumer(IQueueSender queue, ILogger<PaymentProcessedBridgeConsumer> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<PaymentProcessedEvent> context)
    {
        await _queue.SendAsync(BridgeMessage.Serialize(BridgeMessage.PaymentProcessed, context.Message), context.CancellationToken);
        _logger.LogInformation("Forwarded {EventType} for order {OrderId} to SQS", BridgeMessage.PaymentProcessed, context.Message.OrderId);
    }
}
