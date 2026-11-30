using FiapGames.Contracts;
using FiapGames.SqsBridge.Application;
using FiapGames.SqsBridge.Consumers;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace FiapGames.SqsBridge.Tests;

/// <summary>
/// Real MassTransit pipeline (serialization, consumer resolution, DI) on the in-memory
/// transport: publishes the *typed* events other services publish and checks what reaches
/// the queue. Not a substitute for a RabbitMQ run — exchange naming from the contract
/// namespace is only provable against a live broker.
/// </summary>
public class BusWiringTests
{
    [Fact]
    public async Task PublishedEvents_ReachTheQueueAsBridgeMessages()
    {
        var queue = Substitute.For<IQueueSender>();
        var bodies = new List<string>();
        queue.SendAsync(Arg.Do<string>(bodies.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        await using var provider = new ServiceCollection()
            .AddSingleton(queue)
            .AddLogging()
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<UserCreatedBridgeConsumer>();
                x.AddConsumer<PaymentProcessedBridgeConsumer>();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        var userId = Guid.Parse("7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001");
        var orderId = Guid.Parse("9c1f6b2a-3d4e-4f50-8a61-7b8c9d0e0002");
        await harness.Bus.Publish(new UserCreatedEvent(userId, "Ana", "ana@example.com"));
        await harness.Bus.Publish(new PaymentProcessedEvent(orderId, userId, PaymentStatus.Approved));

        Assert.True(await harness.Consumed.Any<UserCreatedEvent>());
        Assert.True(await harness.Consumed.Any<PaymentProcessedEvent>());

        Assert.Contains("""{"type":"UserCreatedEvent","payload":{"userId":"7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001","name":"Ana","email":"ana@example.com"}}""", bodies);
        Assert.Contains("""{"type":"PaymentProcessedEvent","payload":{"orderId":"9c1f6b2a-3d4e-4f50-8a61-7b8c9d0e0002","userId":"7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001","status":"Approved"}}""", bodies);
    }
}
