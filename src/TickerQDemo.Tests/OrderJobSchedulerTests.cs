using FluentAssertions;
using Moq;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Interfaces.Managers;
using TickerQ.Utilities.Models;
using TickerQDemo.Application.Orders;
using TickerQDemo.Infrastructure.Jobs;

namespace TickerQDemo.Tests;

public sealed class OrderJobSchedulerTests
{
    [Fact]
    public async Task ScheduleOrderPipelineAsync_creates_chained_ticker_with_email_retry()
    {
        TimeTickerEntity? captured = null;
        var manager = new Mock<ITimeTickerManager<TimeTickerEntity>>();
        manager.Setup(x => x.AddAsync(It.IsAny<TimeTickerEntity>(), It.IsAny<CancellationToken>()))
            .Callback<TimeTickerEntity, CancellationToken>((ticker, _) => captured = ticker)
            .ReturnsAsync(default(TickerResult<TimeTickerEntity>));

        var scheduler = new OrderJobScheduler(manager.Object);
        var payload = new OrderJobPayload(Guid.NewGuid(), "corr-2");

        await scheduler.ScheduleOrderPipelineAsync(payload, CancellationToken.None);

        captured.Should().NotBeNull();
        captured!.Function.Should().Be(JobNames.ProcessOrder);
        captured.Children.Should().ContainSingle();

        var invoiceJob = captured.Children.Single();
        invoiceJob.Function.Should().Be(JobNames.GenerateInvoice);
        invoiceJob.Children.Should().ContainSingle();

        var emailJob = invoiceJob.Children.Single();
        emailJob.Function.Should().Be(JobNames.SendEmail);
        emailJob.Retries.Should().Be(3);
        emailJob.RetryIntervals.Should().BeEquivalentTo([30, 30, 30]);
    }
}
