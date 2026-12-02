namespace Infrastucture.EventBus;

/// <summary>
/// Interface chính: bất kỳ service nào muốn publish event đều inject interface này.
/// Giúp decouple business logic khỏi cơ sở hạ tầng Kafka cụ thể.
/// </summary>
public interface IEventBus
{
    Task PublishAsync<T>(T @event);
}
