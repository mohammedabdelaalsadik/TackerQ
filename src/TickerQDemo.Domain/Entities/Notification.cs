namespace TickerQDemo.Domain.Entities;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
    public Order? Order { get; set; }
}
