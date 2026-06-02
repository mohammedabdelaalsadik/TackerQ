namespace TickerQDemo.Application.Orders;

public sealed record JobStatusResponse(int Queued, int Running, int Completed, int Failed);
