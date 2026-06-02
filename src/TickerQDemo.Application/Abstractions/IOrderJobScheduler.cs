using TickerQDemo.Application.Orders;

namespace TickerQDemo.Application.Abstractions;

public interface IOrderJobScheduler
{
    Task ScheduleOrderPipelineAsync(OrderJobPayload payload, CancellationToken cancellationToken);
}
