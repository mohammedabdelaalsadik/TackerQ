namespace TickerQDemo.Domain.Entities;

public enum OrderStatus
{
    Created = 0,
    Processing = 1,
    Processed = 2,
    InvoiceGenerated = 3,
    EmailSent = 4,
    CustomerNotified = 5,
    Expired = 6
}

public enum NotificationType
{
    EmailConfirmation = 0,
    CustomerNotification = 1
}

public enum JobExecutionStatus
{
    Started = 0,
    Completed = 1,
    Failed = 2,
    Retrying = 3
}
