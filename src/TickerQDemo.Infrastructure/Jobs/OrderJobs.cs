using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TickerQ.Utilities.Base;
using TickerQ.Utilities.Entities;
using TickerQ.Utilities.Interfaces.Managers;
using TickerQ.Utilities;
using TickerQDemo.Application.Orders;
using TickerQDemo.Domain.Entities;
using TickerQDemo.Infrastructure.Persistence;

namespace TickerQDemo.Infrastructure.Jobs;

public sealed class OrderJobs(
    ApplicationDbContext dbContext,
    ILogger<OrderJobs> logger,
    IHostApplicationLifetime lifetime,
    ITimeTickerManager<TimeTickerEntity> timeTickerManager)
{
    [TickerFunction(JobNames.ProcessOrder)]
    public async Task ProcessOrderJob(TickerFunctionContext<OrderJobPayload> context, CancellationToken cancellationToken)
    {
        var payload = context.Request;
        var log = await StartAsync(JobNames.ProcessOrder, payload, context.RetryCount, cancellationToken);

        try
        {
            var order = await dbContext.Orders.SingleAsync(x => x.Id == payload.OrderId, cancellationToken);
            order.Status = OrderStatus.Processing;
            await dbContext.SaveChangesAsync(cancellationToken);

            for (var step = 1; step <= 5; step++)
            {
                if (lifetime.ApplicationStopping.IsCancellationRequested)
                {
                    logger.LogInformation(
                        "Shutdown requested while {JobName} is running. Completing critical section for OrderId {OrderId} CorrelationId {CorrelationId}",
                        JobNames.ProcessOrder,
                        payload.OrderId,
                        payload.CorrelationId);
                }

                await Task.Delay(TimeSpan.FromSeconds(1), CancellationToken.None);
            }

            order.Status = OrderStatus.Processed;
            order.ProcessedAtUtc = DateTime.UtcNow;
            await CompleteAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            await FailAsync(log, ex, cancellationToken);
            throw;
        }
    }

    [TickerFunction(JobNames.GenerateInvoice)]
    public async Task GenerateInvoiceJob(TickerFunctionContext<OrderJobPayload> context, CancellationToken cancellationToken)
    {
        var payload = context.Request;
        var log = await StartAsync(JobNames.GenerateInvoice, payload, context.RetryCount, cancellationToken);

        try
        {
            var order = await dbContext.Orders.Include(x => x.Invoice).SingleAsync(x => x.Id == payload.OrderId, cancellationToken);
            if (order.Invoice is null)
            {
                dbContext.Invoices.Add(new Invoice
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    Amount = order.TotalPrice,
                    InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{order.Id.ToString("N")[..8].ToUpperInvariant()}"
                });
            }

            order.Status = OrderStatus.InvoiceGenerated;
            await CompleteAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            await FailAsync(log, ex, cancellationToken);
            throw;
        }
    }

    [TickerFunction(JobNames.SendEmail)]
    public async Task SendEmailJob(TickerFunctionContext<OrderJobPayload> context, CancellationToken cancellationToken)
    {
        var payload = context.Request;
        var log = await StartAsync(JobNames.SendEmail, payload, context.RetryCount, cancellationToken);

        try
        {
            if (context.RetryCount < 3)
            {
                logger.LogWarning(
                    "Retry attempt {RetryAttempt} for {JobName} OrderId {OrderId} CorrelationId {CorrelationId}",
                    context.RetryCount + 1,
                    JobNames.SendEmail,
                    payload.OrderId,
                    payload.CorrelationId);

                log.Status = JobExecutionStatus.Retrying;
                log.ErrorMessage = "Simulated SMTP failure.";
                await dbContext.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException("Simulated SMTP failure. TickerQ will retry this job.");
            }

            var order = await dbContext.Orders.SingleAsync(x => x.Id == payload.OrderId, cancellationToken);
            order.Status = OrderStatus.EmailSent;
            dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Type = NotificationType.EmailConfirmation,
                Message = $"Confirmation email sent to {order.Email}."
            });

            await CompleteAsync(log, cancellationToken);

            await timeTickerManager.AddAsync(new TimeTickerEntity
            {
                Function = JobNames.NotifyCustomer,
                Description = "One-time notification scheduled after email success",
                ExecutionTime = DateTime.UtcNow,
                Request = TickerHelper.CreateTickerRequest(payload)
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            await FailAsync(log, ex, cancellationToken);
            throw;
        }
    }

    [TickerFunction(JobNames.NotifyCustomer)]
    public async Task NotifyCustomerJob(TickerFunctionContext<OrderJobPayload> context, CancellationToken cancellationToken)
    {
        var payload = context.Request;
        var log = await StartAsync(JobNames.NotifyCustomer, payload, context.RetryCount, cancellationToken);

        try
        {
            var order = await dbContext.Orders.SingleAsync(x => x.Id == payload.OrderId, cancellationToken);
            order.Status = OrderStatus.CustomerNotified;
            dbContext.Notifications.Add(new Notification
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Type = NotificationType.CustomerNotification,
                Message = "Customer notification queued after confirmation email."
            });

            await CompleteAsync(log, cancellationToken);
        }
        catch (Exception ex)
        {
            await FailAsync(log, ex, cancellationToken);
            throw;
        }
    }

    private async Task<JobExecutionLog> StartAsync(
        string jobName,
        OrderJobPayload payload,
        int retryAttempt,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Job started {JobName} OrderId {OrderId} CorrelationId {CorrelationId} RetryAttempt {RetryAttempt}",
            jobName,
            payload.OrderId,
            payload.CorrelationId,
            retryAttempt);

        var log = new JobExecutionLog
        {
            Id = Guid.NewGuid(),
            JobName = jobName,
            OrderId = payload.OrderId,
            CorrelationId = payload.CorrelationId,
            RetryAttempt = retryAttempt,
            Status = JobExecutionStatus.Started
        };

        dbContext.JobExecutionLogs.Add(log);
        await dbContext.SaveChangesAsync(cancellationToken);
        return log;
    }

    private async Task CompleteAsync(JobExecutionLog log, CancellationToken cancellationToken)
    {
        log.Status = JobExecutionStatus.Completed;
        log.CompletedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Job completed {JobName} OrderId {OrderId} CorrelationId {CorrelationId}",
            log.JobName,
            log.OrderId,
            log.CorrelationId);
    }

    private async Task FailAsync(JobExecutionLog log, Exception exception, CancellationToken cancellationToken)
    {
        log.Status = JobExecutionStatus.Failed;
        log.ErrorMessage = exception.Message;
        log.CompletedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(CancellationToken.None);

        logger.LogError(
            exception,
            "Job failed {JobName} OrderId {OrderId} CorrelationId {CorrelationId} RetryAttempt {RetryAttempt}",
            log.JobName,
            log.OrderId,
            log.CorrelationId,
            log.RetryAttempt);
    }
}
