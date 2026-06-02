namespace TickerQDemo.Domain.Entities;

public sealed class JobExecutionLog
{
    public Guid Id { get; set; }
    public string JobName { get; set; } = string.Empty;
    public Guid? OrderId { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public JobExecutionStatus Status { get; set; }
    public int RetryAttempt { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }
}
