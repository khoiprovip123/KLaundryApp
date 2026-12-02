namespace Infrastucture.EventBus;

/// <summary>
/// Interface handler: implement để xử lý event khi consumer nhận được message.
/// Mỗi event type có thể có một hoặc nhiều handler riêng.
/// </summary>
public interface IEventHandler<T>
{
    Task HandleAsync(T @event);
}
