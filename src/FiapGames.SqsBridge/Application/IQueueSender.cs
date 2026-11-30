namespace FiapGames.SqsBridge.Application;

public interface IQueueSender
{
    /// <summary>Sends one message body. Throws on failure so the broker redelivers (nothing is swallowed).</summary>
    Task SendAsync(string body, CancellationToken cancellationToken = default);
}
