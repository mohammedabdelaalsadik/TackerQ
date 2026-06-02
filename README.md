# TickerQDemo

TickerQDemo is a .NET 9 ASP.NET Core Web API sample that demonstrates a real-world order processing workflow using TickerQ background jobs, Entity Framework Core, PostgreSQL, Serilog, Swagger, and Seq.

## What Is TickerQ?

TickerQ is a .NET background job scheduler for running one-time, delayed, recurring, cron-based, retryable, and chained jobs. It supports persistent job storage through Entity Framework Core, which allows jobs to survive application restarts and continue processing without losing scheduled work.

## Why Use TickerQ?

Use TickerQ when you need background processing with durable scheduling and stronger workflow behavior than a plain `BackgroundService`.

TickerQ is useful for:

- Processing work after an API request completes.
- Scheduling delayed jobs.
- Running recurring maintenance jobs.
- Running cron jobs.
- Retrying failed jobs.
- Chaining jobs so a later step runs only after a previous step succeeds.
- Persisting jobs in a database.

## Project Structure

```text
src/
  TickerQDemo.Api/
  TickerQDemo.Application/
  TickerQDemo.Domain/
  TickerQDemo.Infrastructure/
  TickerQDemo.Tests/
```

The project follows Clean Architecture:

- `Domain`: entities and enums.
- `Application`: DTOs, interfaces, and application services.
- `Infrastructure`: EF Core, PostgreSQL, TickerQ jobs, scheduling, and status queries.
- `Api`: controllers, Swagger, Serilog, startup, and hosted migration service.
- `Tests`: xUnit tests using FluentAssertions and Moq.

## Architecture Diagram

```mermaid
flowchart LR
    Client[Client] --> Api[ASP.NET Core Web API]
    Api --> App[Application Services]
    App --> Db[(PostgreSQL)]
    App --> Scheduler[TickerQ Scheduler]
    Scheduler --> Jobs[Background Jobs]
    Jobs --> Db
    Api --> Swagger[Swagger UI]
    Api --> Seq[Seq Logs]
    Jobs --> Seq

    subgraph Domain
        Order[Order]
        Invoice[Invoice]
        Notification[Notification]
        JobLog[JobExecutionLog]
    end

    App --> Domain
    Jobs --> Domain
```

## Order Processing Sequence

```plantuml
@startuml
actor Client
participant "OrdersController" as Api
participant "OrderService" as Service
database "PostgreSQL" as Db
participant "TickerQ" as TickerQ
participant "ProcessOrderJob" as Process
participant "GenerateInvoiceJob" as Invoice
participant "SendEmailJob" as Email
participant "NotifyCustomerJob" as Notify

Client -> Api: POST /api/orders
Api -> Service: CreateAsync(request, correlationId)
Service -> Db: Save Order
Service -> TickerQ: Schedule chained jobs
Api --> Client: 201 Created

TickerQ -> Process: Run immediately
Process -> Db: Mark order processed
TickerQ -> Invoice: Run on success
Invoice -> Db: Create invoice
TickerQ -> Email: Run on success
Email -> Email: Simulate failures and retry
Email -> Db: Save email notification
Email -> TickerQ: Schedule NotifyCustomerJob
TickerQ -> Notify: Run after email succeeds
Notify -> Db: Save customer notification
@enduml
```

## API Endpoints

### Create Order

```http
POST /api/orders
Content-Type: application/json
X-Correlation-Id: demo-correlation-001

{
  "customerName": "Mohammed Sadik",
  "email": "customer@test.com",
  "totalPrice": 500
}
```

Example response:

```json
{
  "orderId": "a2f94c8d-8c2b-4db8-bf62-f31f7b7815aa",
  "customerName": "Mohammed Sadik",
  "email": "customer@test.com",
  "totalPrice": 500,
  "status": "Created",
  "correlationId": "demo-correlation-001"
}
```

### Job Status

```http
GET /api/jobs/status
```

Example response:

```json
{
  "queued": 0,
  "running": 0,
  "completed": 0,
  "failed": 0
}
```

## Jobs

The order workflow uses these jobs:

- `ProcessOrderJob`: runs immediately after order creation.
- `GenerateInvoiceJob`: runs after order processing succeeds.
- `SendEmailJob`: runs after invoice generation succeeds.
- `NotifyCustomerJob`: runs after email sending succeeds.
- `DailySalesReportJob`: runs every day at midnight.
- `CleanExpiredOrdersJob`: runs every hour.

## Job Type Examples

- One-time job: `NotifyCustomerJob` is scheduled after email success.
- Delayed job: TickerQ `TimeTickerEntity.ExecutionTime` can schedule future execution.
- Recurring job: `CleanExpiredOrdersJob` runs every hour.
- Cron job: `DailySalesReportJob` uses `0 0 0 * * *`.
- Retry job: `SendEmailJob` retries 3 times with 30-second intervals.
- Job chaining: order processing chains `ProcessOrderJob -> GenerateInvoiceJob -> SendEmailJob`, then schedules `NotifyCustomerJob`.

## Retry Handling

`SendEmailJob` intentionally simulates an SMTP failure while `RetryCount < 3`.

TickerQ retry configuration:

```csharp
.SetRetries(3, [30, 30, 30])
```

That means:

- Maximum retries: `3`
- Retry delay: `30` seconds between attempts
- The job logs retry attempts with order id and correlation id
- After the third retry attempt, the simulated email succeeds

## Graceful Shutdown

`ProcessOrderJob` accepts `CancellationToken` and also observes `IHostApplicationLifetime.ApplicationStopping`.

When shutdown is requested:

- The job logs that shutdown was requested.
- The critical order-processing section is allowed to finish.
- Database updates are saved before completion.
- TickerQ persistence keeps queued work in PostgreSQL.

This reduces the risk of data loss during application shutdown.

## Logging

The API uses Serilog with console output and Seq.

Logged fields include:

- Job name
- Job start
- Job completion
- Job failure
- Retry attempt
- Order id
- Correlation id

Seq is available at:

```text
http://localhost:5341
```

## Running Locally

Restore, build, and test:

```bash
dotnet restore
dotnet build
dotnet test
```

Run the API:

```bash
dotnet run --project src/TickerQDemo.Api
```

Swagger is available in development at:

```text
http://localhost:5092/swagger
```

## Running With Docker

The intended Docker Compose services are:

- Web API
- PostgreSQL
- Seq

Run:

```bash
docker compose up --build
```

Then open:

```text
Swagger: http://localhost:8080/swagger
Seq:     http://localhost:5341
```

## Database

The database contains application tables:

- `orders`
- `invoices`
- `notifications`
- `job_execution_logs`

TickerQ operational tables are stored in the `ticker` schema:

- `ticker.TimeTickers`
- `ticker.CronTickers`
- `ticker.CronTickerOccurrences`

Migrations are in:

```text
src/TickerQDemo.Infrastructure/Persistence/Migrations
```

The API applies migrations on startup through `MigrationHostedService`.

## Testing

The tests cover:

- Order creation
- Job scheduling
- Retry behavior
- Job chaining behavior

Run:

```bash
dotnet test
```

## TickerQ vs BackgroundService vs Hangfire

| Feature | TickerQ | BackgroundService | Hangfire |
|---|---:|---:|---:|
| Durable jobs | Yes | No, unless custom-built | Yes |
| One-time jobs | Yes | Manual | Yes |
| Delayed jobs | Yes | Manual | Yes |
| Cron jobs | Yes | Manual | Yes |
| Retry support | Yes | Manual | Yes |
| Job chaining | Yes | Manual | Yes |
| EF Core persistence | Yes | Manual | Yes, with storage providers |
| Dashboard | Library-dependent | No | Yes |
| Best fit | Lightweight durable scheduling in .NET apps | Simple in-process loops | Larger job-processing systems with dashboard needs |

Use `BackgroundService` for simple loops and polling. Use TickerQ when jobs need persistence, retry, cron scheduling, and chaining without building those features yourself. Use Hangfire when you want a mature dashboard-heavy job server ecosystem.
