using System.Net;
using System.Text.Json;
using Amazon.SQS.Model;
using FiapGames.Contracts;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FiapGames.SqsBridge.Tests;

/// <summary>The real sqs-bridge (Program.cs, DI, real SQS client) against ElasticMQ; only RabbitMQ is replaced by the in-memory harness.</summary>
[Collection(ElasticMqCollection.Name)]
[Trait("Category", "Integration")]
public class BridgeApiIntegrationTests(ElasticMqFixture sqsFixture)
{
    private sealed class BridgeFactory(string endpoint, string? queueUrl) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            if (queueUrl is not null) builder.UseSetting("Sqs:QueueUrl", queueUrl);
            builder.UseSetting("Sqs:ServiceUrl", endpoint);
            builder.UseSetting("Sqs:Region", "us-east-1");

            builder.ConfigureTestServices(services =>
            {
                foreach (var d in services.Where(d =>
                             (d.ServiceType.Assembly.GetName().Name?.StartsWith("MassTransit", StringComparison.Ordinal) ?? false)
                             || (d.ImplementationType?.Assembly.GetName().Name?.StartsWith("MassTransit", StringComparison.Ordinal) ?? false)).ToList())
                    services.Remove(d);

                services.AddMassTransitTestHarness(x =>
                {
                    x.AddConsumer<FiapGames.SqsBridge.Consumers.UserCreatedBridgeConsumer>();
                    x.AddConsumer<FiapGames.SqsBridge.Consumers.PaymentProcessedBridgeConsumer>();
                });
            });
        }
    }

    [SkippableFact]
    public async Task Health_and_version_answer_and_an_event_reaches_the_real_queue_as_a_bridge_message()
    {
        sqsFixture.SkipIfUnavailable();
        using var sqs = sqsFixture.NewClient();
        var queueUrl = (await sqs.CreateQueueAsync($"bridge-{Guid.NewGuid():N}")).QueueUrl;
        await using var factory = new BridgeFactory(sqsFixture.Endpoint, queueUrl);
        using var client = factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/version")).StatusCode);

        var userId = Guid.NewGuid();
        var bus = factory.Services.GetRequiredService<IBus>();
        await bus.Publish(new UserCreatedEvent(userId, "Ana", "ana@example.com"));

        string? body = null;
        for (var i = 0; i < 10 && body is null; i++)
        {
            var received = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest { QueueUrl = queueUrl, WaitTimeSeconds = 1, MaxNumberOfMessages = 1 });
            body = received.Messages.FirstOrDefault()?.Body;
        }

        Assert.NotNull(body);
        using var doc = JsonDocument.Parse(body!);
        Assert.Equal("UserCreatedEvent", doc.RootElement.GetProperty("type").GetString());
        Assert.Equal(userId, doc.RootElement.GetProperty("payload").GetProperty("userId").GetGuid());
    }

    [SkippableFact]
    public void Starting_without_a_queue_url_fails_loudly_at_boot()
    {
        sqsFixture.SkipIfUnavailable();
        using var factory = new BridgeFactory(sqsFixture.Endpoint, null);

        var ex = Assert.ThrowsAny<Exception>(() => factory.CreateClient());

        Assert.Contains("Sqs:QueueUrl", ex.ToString());
    }
}
