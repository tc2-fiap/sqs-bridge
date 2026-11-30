using Amazon.Runtime;
using Amazon.SQS;
using Amazon.SQS.Model;
using FiapGames.SqsBridge.Infrastructure;

namespace FiapGames.SqsBridge.Tests;

/// <summary>
/// Runs against an SQS-compatible emulator (ElasticMQ) when SQS_ENDPOINT is set, e.g.
/// <c>docker run -p 9324:9324 softwaremill/elasticmq-native</c> and
/// <c>SQS_ENDPOINT=http://localhost:9324</c>. Skipped otherwise, like every other live-dependency test here.
/// </summary>
public class SqsQueueSenderTests
{
    private static readonly string? Endpoint = Environment.GetEnvironmentVariable("SQS_ENDPOINT");

    [LiveSqsFact]
    public async Task SendAsync_PutsTheBodyOnTheQueueUnchanged()
    {
        using var sqs = new AmazonSQSClient(new BasicAWSCredentials("test", "test"),
            new AmazonSQSConfig { ServiceURL = Endpoint, AuthenticationRegion = "us-east-1" });
        var queueUrl = (await sqs.CreateQueueAsync($"bridge-{Guid.NewGuid():N}")).QueueUrl;
        var sut = new SqsQueueSender(sqs, queueUrl);
        const string body = """{"type":"UserCreatedEvent","payload":{"name":"Ana"}}""";

        await sut.SendAsync(body);

        var received = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest { QueueUrl = queueUrl, WaitTimeSeconds = 2, MaxNumberOfMessages = 1 });
        Assert.Equal(body, Assert.Single(received.Messages).Body);
    }

    [LiveSqsFact]
    public async Task SendAsync_ToAMissingQueue_Throws()
    {
        using var sqs = new AmazonSQSClient(new BasicAWSCredentials("test", "test"),
            new AmazonSQSConfig { ServiceURL = Endpoint, AuthenticationRegion = "us-east-1" });
        var sut = new SqsQueueSender(sqs, $"{Endpoint}/000000000000/does-not-exist");

        await Assert.ThrowsAnyAsync<Exception>(() => sut.SendAsync("x"));
    }
}

public sealed class LiveSqsFactAttribute : FactAttribute
{
    public LiveSqsFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("SQS_ENDPOINT") is null)
            Skip = "Set SQS_ENDPOINT (e.g. http://localhost:9324, ElasticMQ) to run.";
    }
}
