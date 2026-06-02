using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using TickerQDemo.Application.Abstractions;
using TickerQDemo.Application.Orders;
using TickerQDemo.Domain.Entities;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Tests;

public sealed class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_saves_order_and_schedules_pipeline()
    {
        await using var dbContext = CreateDbContext();
        var scheduler = new Mock<IOrderJobScheduler>();
        var service = new OrderService(dbContext, scheduler.Object);

        var response = await service.CreateAsync(
            new CreateOrderRequest("Mohammed Sadik", "customer@test.com", 500),
            "corr-1",
            CancellationToken.None);

        var order = await dbContext.Orders.SingleAsync();
        order.CustomerName.Should().Be("Mohammed Sadik");
        order.Email.Should().Be("customer@test.com");
        order.TotalPrice.Should().Be(500);
        response.CorrelationId.Should().Be("corr-1");

        scheduler.Verify(x => x.ScheduleOrderPipelineAsync(
            It.Is<OrderJobPayload>(p => p.OrderId == order.Id && p.CorrelationId == "corr-1"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
