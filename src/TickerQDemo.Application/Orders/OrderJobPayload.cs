namespace TickerQDemo.Application.Orders;

public sealed record OrderJobPayload(Guid OrderId, string CorrelationId);
