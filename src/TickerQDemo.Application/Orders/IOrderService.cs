namespace TickerQDemo.Application.Orders;

public interface IOrderService
{
    Task<CreateOrderResponse> CreateAsync(CreateOrderRequest request, string? correlationId, CancellationToken cancellationToken);
}
