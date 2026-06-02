using Microsoft.AspNetCore.Mvc;
using TickerQDemo.Application.Orders;

namespace TickerQDemo.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(IOrderService orderService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<CreateOrderResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateOrderResponse>> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var correlationId = HttpContext.Request.Headers.TryGetValue("X-Correlation-Id", out var value)
            ? value.ToString()
            : HttpContext.TraceIdentifier;

        var response = await orderService.CreateAsync(request, correlationId, cancellationToken);
        return Created($"/api/orders/{response.OrderId}", response);
    }
}
