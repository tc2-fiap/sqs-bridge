using Amazon.SQS;
using Amazon.SQS.Model;
using FiapGames.SqsBridge.Infrastructure;

namespace FiapGames.SqsBridge.Tests;

/// <summary>
/// Runs against an SQS-compatible emulator (ElasticMQ) started by <see cref="ElasticMqFixture"/> through Testcontainers.
/// </summary>
[Collection(ElasticMqCollection.Name)]
[Trait("Category", "Integration")]
public class SqsQueueSenderTests(ElasticMqFixture sqsFixture)
{

    [SkippableFact]
    public async Task SendAsync_PutsTheBodyOnTheQueueUnchanged()
    {
        sqsFixture.SkipIfUnavailable();
        using var sqs = sqsFixture.NewClient();
        var queueUrl = (await sqs.CreateQueueAsync($"bridge-{Guid.NewGuid():N}")).QueueUrl;
        var sut = new SqsQueueSender(sqs, queueUrl);
        const string body = """{"type":"UserCreatedEvent","payload":{"name":"Ana"}}""";

        await sut.SendAsync(body);

        var received = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest { QueueUrl = queueUrl, WaitTimeSeconds = 2, MaxNumberOfMessages = 1 });
        Assert.Equal(body, Assert.Single(received.Messages).Body);
    }

    [SkippableFact]
    public async Task SendAsync_ToAMissingQueue_Throws()
    {
        sqsFixture.SkipIfUnavailable();
        using var sqs = sqsFixture.NewClient();
        var sut = new SqsQueueSender(sqs, $"{sqsFixture.Endpoint}/000000000000/does-not-exist");

        await Assert.ThrowsAnyAsync<Exception>(() => sut.SendAsync("x"));
    }
}
