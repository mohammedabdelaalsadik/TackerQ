namespace TickerQDemo.Application.Abstractions;

using TickerQDemo.Application.Orders;

public interface IJobStatusService
{
    Task<JobStatusResponse> GetStatusAsync(CancellationToken cancellationToken);
}
