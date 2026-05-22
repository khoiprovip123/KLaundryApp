using Domain.EventBus;

namespace Domain.Events;

/// <summary>
/// Event được publish khi tạo user mới.
/// [EventName] là key dùng để route message trong Kafka EventBus.
/// </summary>
[EventName("UserCreated")]
public class UserCreatedEvent
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
