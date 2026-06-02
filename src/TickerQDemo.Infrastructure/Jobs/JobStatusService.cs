using Microsoft.EntityFrameworkCore;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Enums;
using TickerQDemo.Application.Abstractions;
using TickerQDemo.Application.Orders;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Infrastructure.Jobs;

public sealed class JobStatusService(ApplicationDbContext dbContext) : IJobStatusService
{
    public async Task<JobStatusResponse> GetStatusAsync(CancellationToken cancellationToken)
    {
        var timeTickers = dbContext.Set<TimeTickerEntity>().AsNoTracking();
        var cronOccurrences = dbContext.Set<CronTickerOccurrenceEntity<CronTickerEntity>>().AsNoTracking();

        var queued = await timeTickers.CountAsync(x => x.Status == TickerStatus.Idle || x.Status == TickerStatus.Queued, cancellationToken)
            + await cronOccurrences.CountAsync(x => x.Status == TickerStatus.Idle || x.Status == TickerStatus.Queued, cancellationToken);

        var running = await timeTickers.CountAsync(x => x.Status == TickerStatus.InProgress, cancellationToken)
            + await cronOccurrences.CountAsync(x => x.Status == TickerStatus.InProgress, cancellationToken);

        var completed = await timeTickers.CountAsync(x => x.Status == TickerStatus.Done || x.Status == TickerStatus.DueDone, cancellationToken)
            + await cronOccurrences.CountAsync(x => x.Status == TickerStatus.Done || x.Status == TickerStatus.DueDone, cancellationToken);

        var failed = await timeTickers.CountAsync(x => x.Status == TickerStatus.Failed, cancellationToken)
            + await cronOccurrences.CountAsync(x => x.Status == TickerStatus.Failed, cancellationToken);

        return new JobStatusResponse(queued, running, completed, failed);
    }
}
