using Domain.EventBus;
using Domain.Events;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace LaundryAPI.Controllers
{
    /// <summary>
    /// Controller test flow Kafka EventBus end-to-end:
    /// POST /api/testkafka/publish-user-created
    ///   -> IEventBus.PublishAsync(UserCreatedEvent)
    ///   -> Kafka Producer publish topic với Key="UserCreated"
    ///   -> KafkaConsumerService đọc message
    ///   -> EventDispatcher.DispatchAsync("UserCreated", json)
    ///   -> UserCreatedEventHandler.HandleAsync(event)
    /// </summary>
    [Route("api/[controller]")]
    [ApiController]
    public class TestKafkaController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IEventBus _eventBus;

        public TestKafkaController(IEventBus eventBus, IConfiguration configuration)
        {
            _configuration = configuration;
            _eventBus = eventBus;
        }

        [HttpPost("publish-user-created")]
        public async Task<IActionResult> PublishUserCreated([FromBody] UserCreatedEvent @event)
        {
            // Bước 1: Controller gọi IEventBus.PublishAsync
            // Bước 2: KafkaEventBus serialize và gửi lên Kafka
            // Bước 3: KafkaConsumerService nhận và gọi UserCreatedEventHandler
            await _eventBus.PublishAsync(@event);

            return Ok(new { message = "Event published", eventName = "UserCreated", data = @event });
        }

        [HttpPost("publish-raw")]
        public async Task<IActionResult> PublishRaw([FromBody] object payload)
        {
            await _eventBus.PublishAsync(payload);
            return Ok(new { message = "Raw event published" });
        }

        [HttpPost("test-get-evn")]
        public async Task<IActionResult> TestGetEvnByPods([FromBody] object payload)
        {
            var value = _configuration["FeatureManagement:EnableNewFeature"];

            return Ok(new
            {
                FeatureManagement_RuleApplicationUserOnRole = value
            });
        }
    }
}
