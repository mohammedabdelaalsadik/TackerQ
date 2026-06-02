using Microsoft.EntityFrameworkCore;
using TickerQDemo.Domain.Entities;

namespace TickerQDemo.Application.Abstractions;

public interface IApplicationDbContext
{
    DbSet<Order> Orders { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<Notification> Notifications { get; }
    DbSet<JobExecutionLog> JobExecutionLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
