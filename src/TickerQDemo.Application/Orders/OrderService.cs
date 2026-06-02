using TickerQDemo.Application.Abstractions;
using TickerQDemo.Domain.Entities;

namespace TickerQDemo.Application.Orders;

public sealed class OrderService(IApplicationDbContext dbContext, IOrderJobScheduler jobScheduler) : IOrderService
{
    public async Task<CreateOrderResponse> CreateAsync(
        CreateOrderRequest request,
        string? correlationId,
        CancellationToken cancellationToken)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerName = request.CustomerName,
            Email = request.Email,
            TotalPrice = request.TotalPrice,
            CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? Guid.NewGuid().ToString("N") : correlationId,
            ExpiresAtUtc = DateTime.UtcNow.AddDays(30)
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync(cancellationToken);

        await jobScheduler.ScheduleOrderPipelineAsync(
            new OrderJobPayload(order.Id, order.CorrelationId),
            cancellationToken);

        return new CreateOrderResponse(
            order.Id,
            order.CustomerName,
            order.Email,
            order.TotalPrice,
            order.Status.ToString(),
            order.CorrelationId);
    }
}
