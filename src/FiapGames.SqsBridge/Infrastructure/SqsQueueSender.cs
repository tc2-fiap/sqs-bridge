using Amazon.SQS;
using Amazon.SQS.Model;
using FiapGames.SqsBridge.Application;

namespace FiapGames.SqsBridge.Infrastructure;

public sealed class SqsQueueSender : IQueueSender
{
    private readonly IAmazonSQS _sqs;
    private readonly string _queueUrl;

    public SqsQueueSender(IAmazonSQS sqs, string queueUrl)
    {
        _sqs = sqs;
        _queueUrl = queueUrl;
    }

    public async Task SendAsync(string body, CancellationToken cancellationToken = default)
    {
        await _sqs.SendMessageAsync(new SendMessageRequest { QueueUrl = _queueUrl, MessageBody = body }, cancellationToken);
    }
}
