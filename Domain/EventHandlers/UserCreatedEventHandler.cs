using Domain.EventBus;
using Domain.Events;
using Microsoft.Extensions.Logging;

namespace Domain.EventHandlers;

/// <summary>
/// Handler xử lý UserCreatedEvent.
/// Đăng ký Scoped để có thể inject DbContext, repository, v.v. nếu cần.
/// EventDispatcher tự tạo scope mới trước khi resolve handler này.
/// </summary>
public class UserCreatedEventHandler : IEventHandler<UserCreatedEvent>
{
    private readonly ILogger<UserCreatedEventHandler> _logger;

    public UserCreatedEventHandler(ILogger<UserCreatedEventHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleAsync(UserCreatedEvent @event)
    {
        // TODO: thêm business logic thực tế ở đây:
        // - Gửi email chào mừng
        // - Tạo profile người dùng
        // - Thống kê analytics

        _logger.LogInformation(
            "[EventHandler] User created: UserName='{UserName}', Email='{Email}', At={CreatedAt}",
            @event.UserName, @event.Email, @event.CreatedAt);

        Console.WriteLine($"[EventHandler] User created: {@event.UserName}");
        return Task.CompletedTask;
    }
}
