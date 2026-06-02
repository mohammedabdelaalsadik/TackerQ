using Microsoft.AspNetCore.Mvc;
using TickerQDemo.Application.Abstractions;
using TickerQDemo.Application.Orders;

namespace TickerQDemo.Api.Controllers;

[ApiController]
[Route("api/jobs")]
public sealed class JobsController(IJobStatusService statusService) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<JobStatusResponse>(StatusCodes.Status200OK)]
    public Task<JobStatusResponse> Status(CancellationToken cancellationToken)
    {
        return statusService.GetStatusAsync(cancellationToken);
    }
}
