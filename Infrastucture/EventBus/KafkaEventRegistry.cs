using System.Reflection;

namespace Infrastucture.EventBus;

/// <summary>
/// Registry lưu bảng ánh xạ EventName (string) -> Type (class event).
/// Được đăng ký Singleton và populate khi startup.
/// Consumer dùng registry này để biết phải deserialize thành type nào.
/// </summary>
public class KafkaEventRegistry
{
    private readonly Dictionary<string, Type> _eventTypes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Đăng ký event type T, đọc EventName từ [EventName] attribute.
    /// Ném exception nếu class thiếu attribute để fail-fast khi startup.
    /// </summary>
    public KafkaEventRegistry Register<T>() where T : class
    {
        var attr = typeof(T).GetCustomAttribute<EventNameAttribute>()
            ?? throw new InvalidOperationException(
                $"Class '{typeof(T).Name}' thiếu [EventName] attribute. " +
                "Hãy thêm [EventName(\"TênEvent\")] vào class event.");

        _eventTypes[attr.Name] = typeof(T);
        return this;
    }

    /// <summary>
    /// Tra cứu Type tương ứng với EventName nhận được từ Kafka message Key.
    /// Trả về null nếu không có handler được đăng ký cho EventName đó.
    /// </summary>
    public Type? Resolve(string eventName) =>
        _eventTypes.TryGetValue(eventName, out var type) ? type : null;
}
