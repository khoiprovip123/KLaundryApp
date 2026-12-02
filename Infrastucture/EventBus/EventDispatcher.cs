using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Infrastucture.EventBus;

/// <summary>
/// Nhận raw message từ Consumer, tìm đúng event type và gọi handler tương ứng.
/// Tách riêng khỏi Consumer để dễ unit test.
/// </summary>
public class EventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly KafkaEventRegistry _registry;
    private readonly ILogger<EventDispatcher> _logger;

    public EventDispatcher(
        IServiceProvider serviceProvider,
        KafkaEventRegistry registry,
        ILogger<EventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _registry = registry;
        _logger = logger;
    }

    public async Task DispatchAsync(string eventName, string json)
    {
        // Bước 1: Tìm Type tương ứng với EventName
        var eventType = _registry.Resolve(eventName);
        if (eventType is null)
        {
            // TODO: gửi vào dead-letter topic nếu muốn tracing unhandled events
            _logger.LogWarning("Không có handler đăng ký cho EventName='{EventName}'. Bỏ qua.", eventName);
            return;
        }

        // Bước 2: Deserialize JSON thành đúng event object
        var @event = JsonSerializer.Deserialize(json, eventType, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (@event is null)
        {
            _logger.LogWarning("Deserialize thất bại cho EventName='{EventName}'.", eventName);
            return;
        }

        // Bước 3: Tạo scope mới để handler có thể inject Scoped services (DbContext, v.v.)
        using var scope = _serviceProvider.CreateScope();

        var handlerType = typeof(IEventHandler<>).MakeGenericType(eventType);
        var handler = scope.ServiceProvider.GetService(handlerType);

        if (handler is null)
        {
            _logger.LogWarning("Handler chưa được đăng ký DI cho EventName='{EventName}'.", eventName);
            return;
        }

        // Bước 4: Gọi HandleAsync qua reflection (generic type không biết lúc compile)
        var method = handlerType.GetMethod(nameof(IEventHandler<object>.HandleAsync))!;
        await (Task)method.Invoke(handler, new[] { @event })!;
    }
}
