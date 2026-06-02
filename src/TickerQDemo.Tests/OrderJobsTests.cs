using System.Reflection;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Moq;
using TickerQ.Utilities.Base;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Interfaces.Managers;
using TickerQ.Utilities.Models;
using TickerQDemo.Application.Orders;
using TickerQDemo.Domain.Entities;
using TickerQDemo.Infrastructure.Jobs;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Tests;

public sealed class OrderJobsTests
{
    [Fact]
    public async Task SendEmailJob_records_failure_before_tickerq_retry()
    {
        await using var dbContext = CreateDbContext();
        var order = await AddOrderAsync(dbContext);
        var jobs = CreateJobs(dbContext, out var manager);

        var act = () => jobs.SendEmailJob(
            CreateContext(new OrderJobPayload(order.Id, order.CorrelationId), retryCount: 0),
            CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Simulated SMTP failure*");

        var log = await dbContext.JobExecutionLogs.SingleAsync(x => x.JobName == JobNames.SendEmail);
        log.Status.Should().Be(JobExecutionStatus.Failed);
        log.RetryAttempt.Should().Be(0);
        manager.Verify(x => x.AddAsync(It.IsAny<TimeTickerEntity>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendEmailJob_schedules_notify_customer_after_retry_success()
    {
        await using var dbContext = CreateDbContext();
        var order = await AddOrderAsync(dbContext);
        var jobs = CreateJobs(dbContext, out var manager);

        await jobs.SendEmailJob(
            CreateContext(new OrderJobPayload(order.Id, order.CorrelationId), retryCount: 3),
            CancellationToken.None);

        var reloaded = await dbContext.Orders.Include(x => x.Notifications).SingleAsync(x => x.Id == order.Id);
        reloaded.Status.Should().Be(OrderStatus.EmailSent);
        reloaded.Notifications.Should().ContainSingle(x => x.Type == NotificationType.EmailConfirmation);

        manager.Verify(x => x.AddAsync(
            It.Is<TimeTickerEntity>(ticker => ticker.Function == JobNames.NotifyCustomer),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static OrderJobs CreateJobs(ApplicationDbContext dbContext, out Mock<ITimeTickerManager<TimeTickerEntity>> manager)
    {
        manager = new Mock<ITimeTickerManager<TimeTickerEntity>>();
        manager.Setup(x => x.AddAsync(It.IsAny<TimeTickerEntity>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(default(TickerResult<TimeTickerEntity>));

        var lifetime = new Mock<IHostApplicationLifetime>();
        return new OrderJobs(
            dbContext,
            Mock.Of<ILogger<OrderJobs>>(),
            lifetime.Object,
            manager.Object);
    }

    private static async Task<Order> AddOrderAsync(ApplicationDbContext dbContext)
    {
        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerName = "Mohammed Sadik",
            Email = "customer@test.com",
            TotalPrice = 500,
            CorrelationId = Guid.NewGuid().ToString("N")
        };

        dbContext.Orders.Add(order);
        await dbContext.SaveChangesAsync();
        return order;
    }

    private static TickerFunctionContext<OrderJobPayload> CreateContext(OrderJobPayload payload, int retryCount)
    {
        var context = new TickerFunctionContext();
        var field = typeof(TickerFunctionContext).GetField("<RetryCount>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
        field?.SetValue(context, retryCount);

        return new TickerFunctionContext<OrderJobPayload>(context, payload);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
