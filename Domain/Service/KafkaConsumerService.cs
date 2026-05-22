using Confluent.Kafka;
using Domain.EventBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Domain.Service;

/// <summary>
/// BackgroundService chạy liên tục, lắng nghe Kafka topic và dispatch event vào đúng handler.
///
/// Flow:
///   Kafka message arrived
///     -> lấy message.Key (EventName)
///     -> EventDispatcher.DispatchAsync(eventName, json)
///       -> KafkaEventRegistry.Resolve(eventName) -> Type
///       -> JsonSerializer.Deserialize -> event object
///       -> IServiceProvider.GetService(IEventHandler<T>) -> handler
///       -> handler.HandleAsync(event)
/// </summary>
public class KafkaConsumerService : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly EventDispatcher _dispatcher;
    private readonly ILogger<KafkaConsumerService> _logger;

    public KafkaConsumerService(
        IConfiguration config,
        EventDispatcher dispatcher,
        ILogger<KafkaConsumerService> logger)
    {
        _config = config;
        _dispatcher = dispatcher;
        _logger = logger;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Chạy trong Task.Run để không block startup của ASP.NET (Consume là blocking call)
        return Task.Run(() => ConsumeLoop(stoppingToken), stoppingToken);
    }

    private async Task ConsumeLoop(CancellationToken stoppingToken)
    {
        var bootstrap = _config["Kafka:BootstrapServers"]
            ?? throw new InvalidOperationException("Thiếu Kafka:BootstrapServers");
        var topic = _config["Kafka:Topic"]
            ?? throw new InvalidOperationException("Thiếu Kafka:Topic");
        var groupId = _config["Kafka:GroupId"]
            ?? throw new InvalidOperationException("Thiếu Kafka:GroupId");

        var consumerConfig = new ConsumerConfig
        {
            BootstrapServers = bootstrap,
            GroupId = groupId,
            AutoOffsetReset = AutoOffsetReset.Earliest,
            // TODO: tắt AutoCommit + gọi consumer.Commit(result) thủ công sau HandleAsync
            // để đảm bảo at-least-once (không mất message khi handler lỗi).
            EnableAutoCommit = true
        };

        using var consumer = new ConsumerBuilder<string, string>(consumerConfig).Build();
        consumer.Subscribe(topic);

        _logger.LogInformation(
            "KafkaConsumer started. Topic='{Topic}', GroupId='{GroupId}'", topic, groupId);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Bước 1: Blocking call - chờ message mới từ Kafka
                var result = consumer.Consume(stoppingToken);

                // Bước 2: Lấy EventName từ Key và payload từ Value
                var eventName = result.Message.Key;
                var json = result.Message.Value;

                _logger.LogDebug(
                    "Consumed message Key='{EventName}', Partition={Partition}, Offset={Offset}",
                    eventName, result.Partition.Value, result.Offset.Value);

                // Bước 3: Dispatch sang handler tương ứng
                await _dispatcher.DispatchAsync(eventName, json);

                // TODO: nếu tắt AutoCommit, commit offset ở đây:
                // consumer.Commit(result);
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown khi app dừng
                break;
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Lỗi Kafka consume: {Reason}", ex.Error.Reason);
                // TODO: retry policy hoặc gửi vào dead-letter queue
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi không mong muốn khi xử lý Kafka message");
            }
        }

        consumer.Close();
        _logger.LogInformation("KafkaConsumer stopped.");
    }
}
