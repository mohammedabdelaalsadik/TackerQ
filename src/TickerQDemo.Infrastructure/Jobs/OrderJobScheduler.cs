using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Enums;
using TickerQ.Utilities.Interfaces.Managers;
using TickerQ.Utilities.Managers;
using TickerQDemo.Application.Abstractions;
using TickerQDemo.Application.Orders;

namespace TickerQDemo.Infrastructure.Jobs;

public sealed class OrderJobScheduler(ITimeTickerManager<TimeTickerEntity> timeTickerManager) : IOrderJobScheduler
{
    public async Task ScheduleOrderPipelineAsync(OrderJobPayload payload, CancellationToken cancellationToken)
    {
        var chain = FluentChainTickerBuilder<TimeTickerEntity>
            .BeginWith(parent => parent
                .SetFunction(JobNames.ProcessOrder)
                .SetDescription("Process a newly created order")
                .SetExecutionTime(DateTime.UtcNow)
                .SetRequest(payload))
            .WithFirstChild(invoice => invoice
                .SetFunction(JobNames.GenerateInvoice)
                .SetDescription("Generate an invoice after order processing")
                .SetRunCondition(RunCondition.OnSuccess)
                .SetRequest(payload))
            .WithFirstGrandChild(email => email
                .SetFunction(JobNames.SendEmail)
                .SetDescription("Send confirmation email with fixed retry delay")
                .SetRunCondition(RunCondition.OnSuccess)
                .SetRetries(3, [30, 30, 30])
                .SetRequest(payload))
            .Build();

        await timeTickerManager.AddAsync(chain, cancellationToken);
    }
}
