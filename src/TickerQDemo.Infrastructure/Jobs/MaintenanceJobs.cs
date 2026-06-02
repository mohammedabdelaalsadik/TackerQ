using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TickerQ.Utilities.Base;
using TickerQDemo.Domain.Entities;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Infrastructure.Jobs;

public sealed class MaintenanceJobs(ApplicationDbContext dbContext, ILogger<MaintenanceJobs> logger)
{
    [TickerFunction(JobNames.DailySalesReport, cronExpression: "0 0 0 * * *")]
    public async Task DailySalesReportJob(TickerFunctionContext context, CancellationToken cancellationToken)
    {
        var today = DateTime.UtcNow.Date;
        var yesterday = today.AddDays(-1);

        var total = await dbContext.Orders
            .Where(x => x.CreatedAtUtc >= yesterday && x.CreatedAtUtc < today)
            .SumAsync(x => x.TotalPrice, cancellationToken);

        logger.LogInformation(
            "Daily sales report completed for {ReportDate}. TotalSales {TotalSales}",
            yesterday,
            total);
    }

    [TickerFunction(JobNames.CleanExpiredOrders, cronExpression: "0 0 * * * *")]
    public async Task CleanExpiredOrdersJob(TickerFunctionContext context, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var expired = await dbContext.Orders
            .Where(x => x.ExpiresAtUtc <= now && x.Status != OrderStatus.Expired)
            .ToListAsync(cancellationToken);

        foreach (var order in expired)
        {
            order.Status = OrderStatus.Expired;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Clean expired orders completed. ExpiredOrders {ExpiredOrders}", expired.Count);
    }
}
