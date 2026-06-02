namespace TickerQDemo.Application.Orders;

public sealed record CreateOrderResponse(
    Guid OrderId,
    string CustomerName,
    string Email,
    decimal TotalPrice,
    string Status,
    string CorrelationId);
