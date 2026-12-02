namespace Infrastucture.EventBus;

/// <summary>
/// Gắn vào class event để định danh tên khi gửi/nhận qua Kafka.
/// Tên này được dùng làm message.Key để consumer biết phải dispatch vào handler nào.
/// Tương tự cơ chế EventName trong ABP Distributed Event Bus.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class EventNameAttribute : Attribute
{
    public string Name { get; }

    public EventNameAttribute(string name)
    {
        Name = name;
    }
}
