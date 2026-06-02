namespace TickerQDemo.Infrastructure.Jobs;

public static class JobNames
{
    public const string ProcessOrder = "process-order";
    public const string GenerateInvoice = "generate-invoice";
    public const string SendEmail = "send-email";
    public const string NotifyCustomer = "notify-customer";
    public const string DailySalesReport = "daily-sales-report";
    public const string CleanExpiredOrders = "clean-expired-orders";
}
