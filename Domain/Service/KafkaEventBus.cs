using System.Reflection;
using System.Text.Json;
using Confluent.Kafka;
using Domain.EventBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Domain.Service;

/// <summary>
/// Triển khai IEventBus dùng Confluent.Kafka Producer.
/// Flow: PublishAsync(event) -> serialize JSON -> publish Kafka với Key = EventName
/// Đăng ký Singleton vì IProducer thread-safe và khuyến nghị tái sử dụng.
/// </summary>
public class KafkaEventBus : IEventBus, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaEventBus> _logger;

    public KafkaEventBus(IConfiguration config, ILogger<KafkaEventBus> logger)
    {
        _logger = logger;

        var bootstrap = config["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("Thiếu cấu hình Kafka:BootstrapServers trong appsettings.json");

        _topic = config["Kafka:Topic"]
            ?? throw new InvalidOperationException("Thiếu cấu hình Kafka:Topic trong appsettings.json");

        _producer = new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = bootstrap,
            // Đảm bảo message không bị mất khi broker ack
            Acks = Acks.All,
            // TODO: bật EnableIdempotence = true để exactly-once semantics
        }).Build();
    }

    /// <summary>
    /// Publish event lên Kafka topic.
    /// message.Key = EventName (từ [EventName] attribute hoặc tên class).
    /// message.Value = JSON serialize của event.
    /// </summary>
    public async Task PublishAsync<T>(T @event)
    {
        // Lấy EventName: ưu tiên từ attribute, fallback tên class
        var eventName = typeof(T).GetCustomAttribute<EventNameAttribute>()?.Name
            ?? typeof(T).Name;

        var json = JsonSerializer.Serialize(@event);

        _logger.LogDebug("Publishing event '{EventName}' to topic '{Topic}'", eventName, _topic);

        await _producer.ProduceAsync(_topic, new Message<string, string>
        {
            Key = eventName,    // Consumer dùng Key này để map sang đúng handler
            Value = json
        });

        // TODO: Outbox pattern - lưu vào DB trước khi publish để đảm bảo
        // message không bị mất nếu app crash sau khi ghi DB nhưng trước khi publish Kafka.
        // Khi đó dùng một background job để relay từ outbox table sang Kafka.

        _logger.LogInformation("Published event '{EventName}' to topic '{Topic}'", eventName, _topic);
    }

    public void Dispose() => _producer.Dispose();
}
