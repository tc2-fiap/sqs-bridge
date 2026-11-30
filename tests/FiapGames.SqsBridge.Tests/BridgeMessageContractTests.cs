using System.Text.Json;
using FiapGames.Contracts;
using FiapGames.SqsBridge.Contracts;

namespace FiapGames.SqsBridge.Tests;

/// <summary>
/// The wire contract with notifications-function. The literal bodies below are pinned
/// identically in that repo's FunctionTests: change one side and the other's suite fails.
/// </summary>
public class BridgeMessageContractTests
{
    private static readonly Guid UserId = Guid.Parse("7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001");
    private static readonly Guid OrderId = Guid.Parse("9c1f6b2a-3d4e-4f50-8a61-7b8c9d0e0002");

    private static void AssertSameJson(string expected, string actual) =>
        Assert.Equal(JsonSerializer.Serialize(JsonDocument.Parse(expected).RootElement),
                     JsonSerializer.Serialize(JsonDocument.Parse(actual).RootElement));

    [Fact]
    public void UserCreated_SerializesToTheAgreedBody() =>
        AssertSameJson(
            """{"type":"UserCreatedEvent","payload":{"userId":"7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001","name":"Ana","email":"ana@example.com"}}""",
            BridgeMessage.Serialize(BridgeMessage.UserCreated, new UserCreatedEvent(UserId, "Ana", "ana@example.com")));

    [Fact]
    public void PaymentProcessed_SerializesEnumAsAString() =>
        AssertSameJson(
            """{"type":"PaymentProcessedEvent","payload":{"orderId":"9c1f6b2a-3d4e-4f50-8a61-7b8c9d0e0002","userId":"7b0d1c7e-5f1a-4a54-9a64-0c3b3c6f0001","status":"Approved"}}""",
            BridgeMessage.Serialize(BridgeMessage.PaymentProcessed, new PaymentProcessedEvent(OrderId, UserId, PaymentStatus.Approved)));

    [Fact]
    public void PaymentProcessed_Rejected_IsAlsoAString() =>
        Assert.Contains("\"status\":\"Rejected\"",
            BridgeMessage.Serialize(BridgeMessage.PaymentProcessed, new PaymentProcessedEvent(OrderId, UserId, PaymentStatus.Rejected)));
}
