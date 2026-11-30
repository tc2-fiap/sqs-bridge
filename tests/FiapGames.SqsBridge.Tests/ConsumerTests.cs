using FiapGames.Contracts;
using FiapGames.SqsBridge.Application;
using FiapGames.SqsBridge.Consumers;
using MassTransit;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace FiapGames.SqsBridge.Tests;

public class ConsumerTests
{
    private readonly IQueueSender _queue = Substitute.For<IQueueSender>();

    private static ConsumeContext<T> Context<T>(T message) where T : class
    {
        var context = Substitute.For<ConsumeContext<T>>();
        context.Message.Returns(message);
        context.CancellationToken.Returns(CancellationToken.None);
        return context;
    }

    [Fact]
    public async Task UserCreated_IsForwardedToTheQueueAsABridgeMessage()
    {
        var sut = new UserCreatedBridgeConsumer(_queue, NullLogger<UserCreatedBridgeConsumer>.Instance);
        var userId = Guid.NewGuid();

        await sut.Consume(Context(new UserCreatedEvent(userId, "Ana", "ana@example.com")));

        await _queue.Received(1).SendAsync(
            Arg.Is<string>(b => b.Contains("\"type\":\"UserCreatedEvent\"") && b.Contains(userId.ToString()) && b.Contains("ana@example.com")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task PaymentProcessed_IsForwardedToTheQueueAsABridgeMessage()
    {
        var sut = new PaymentProcessedBridgeConsumer(_queue, NullLogger<PaymentProcessedBridgeConsumer>.Instance);

        await sut.Consume(Context(new PaymentProcessedEvent(Guid.NewGuid(), Guid.NewGuid(), PaymentStatus.Rejected)));

        await _queue.Received(1).SendAsync(
            Arg.Is<string>(b => b.Contains("\"type\":\"PaymentProcessedEvent\"") && b.Contains("\"status\":\"Rejected\"")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task WhenSqsFails_TheExceptionPropagates_SoTheBrokerRedeliversInsteadOfLosingTheEvent()
    {
        _queue.SendAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromException(new HttpRequestException("sqs down")));
        var sut = new UserCreatedBridgeConsumer(_queue, NullLogger<UserCreatedBridgeConsumer>.Instance);

        await Assert.ThrowsAsync<HttpRequestException>(() => sut.Consume(Context(new UserCreatedEvent(Guid.NewGuid(), "Ana", "a@b.c"))));
    }
}
