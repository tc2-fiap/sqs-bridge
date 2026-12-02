using Amazon.Runtime;
using Amazon.SQS;
using FiapGames.SqsBridge.Application;
using FiapGames.SqsBridge.Consumers;
using FiapGames.SqsBridge.Infrastructure;
using MassTransit;
using Serilog;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

// Do not announce the web server ("Server: Kestrel") to every client (notes.md 110).
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new CompactJsonFormatter()));

// Fail at boot, loudly, on missing config: a bridge that starts without a queue URL
// would otherwise only fail per message, deep inside MassTransit's retry loop.
var queueUrl = builder.Configuration["Sqs:QueueUrl"];
if (string.IsNullOrWhiteSpace(queueUrl))
    throw new InvalidOperationException("Sqs:QueueUrl is required (the notifications-function stack's QueueUrl output).");

builder.Services.AddSingleton<IAmazonSQS>(_ =>
{
    // Credentials come from the standard AWS environment variables (AWS_ACCESS_KEY_ID /
    // AWS_SECRET_ACCESS_KEY, sourced from a Kubernetes Secret) via the SDK's default chain.
    var config = new AmazonSQSConfig();
    var serviceUrl = builder.Configuration["Sqs:ServiceUrl"];
    if (!string.IsNullOrWhiteSpace(serviceUrl))
    {
        // Only for local testing against an SQS-compatible emulator (ElasticMQ/LocalStack).
        config.ServiceURL = serviceUrl;
        config.AuthenticationRegion = builder.Configuration["Sqs:Region"] ?? "us-east-1";
        return new AmazonSQSClient(new BasicAWSCredentials("test", "test"), config);
    }

    config.RegionEndpoint = Amazon.RegionEndpoint.GetBySystemName(builder.Configuration["Sqs:Region"] ?? "us-east-1");
    return new AmazonSQSClient(config);
});
builder.Services.AddSingleton<IQueueSender>(sp => new SqsQueueSender(sp.GetRequiredService<IAmazonSQS>(), queueUrl));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<UserCreatedBridgeConsumer>();
    x.AddConsumer<PaymentProcessedBridgeConsumer>();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            builder.Configuration["RabbitMq:Host"] ?? "localhost",
            builder.Configuration["RabbitMq:VirtualHost"] ?? "/",
            h =>
            {
                h.Username(builder.Configuration["RabbitMq:Username"] ?? "guest");
                h.Password(builder.Configuration["RabbitMq:Password"] ?? "guest");
            });

        // Explicit, service-scoped queue names (orders-api's Program.cs explains why
        // MassTransit's default naming is unsafe). These are the bridge's own queues, so
        // it receives its own copy of each event alongside any other subscriber.
        cfg.ReceiveEndpoint("sqs-bridge-user-created", e =>
        {
            e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<UserCreatedBridgeConsumer>(context);
        });

        cfg.ReceiveEndpoint("sqs-bridge-payment-processed", e =>
        {
            e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
            e.ConfigureConsumer<PaymentProcessedBridgeConsumer>(context);
        });
    });
});

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSerilogRequestLogging();

app.MapHealthChecks("/health");
app.MapGet("/version", () =>
{
    var (sha, buildTime) = FiapGames.Shared.Infrastructure.BuildInfo.Read();
    return Results.Ok(new { sha, buildTime });
});

try
{
    Log.Information("sqs-bridge starting");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "sqs-bridge terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
