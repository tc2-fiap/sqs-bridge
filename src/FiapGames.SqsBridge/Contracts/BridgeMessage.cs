using System.Text.Json;
using System.Text.Json.Serialization;

namespace FiapGames.SqsBridge.Contracts;

/// <summary>
/// The SQS message body: the original event's type name plus its JSON. This is the
/// wire contract with notifications-function — its tests pin the same literal bodies
/// (see BridgeMessageContractTests here and FunctionTests there).
/// </summary>
public static class BridgeMessage
{
    public const string UserCreated = "UserCreatedEvent";
    public const string PaymentProcessed = "PaymentProcessedEvent";

    // camelCase, and enums as strings ("Approved"), so the body is readable in the
    // SQS console and does not depend on enum ordinals staying put.
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static string Serialize<T>(string type, T payload) =>
        JsonSerializer.Serialize(new { type, payload }, Json);
}
