
using Microsoft.AspNetCore.Mvc;
using Parcelly.Api.Services;

namespace Parcelly.Api.Controllers;

[ApiController]
[Route("hubs")]
public class HubsController(IParcelService service) : ControllerBase
{
    [HttpGet("{hubId:int}/overdue-parcels")]
    public async Task<ActionResult> GetOverDueParcels(
        int hubId,
        [FromQuery] string? asOf,
        [FromQuery] int olderThanHours,
        [FromQuery] int limit = 50)
    {
        if (string.IsNullOrWhiteSpace(asOf))
        {
            return BadRequest(new
            {
                parameter = "asOf",
                message = "asOf is missing"
            });
        }

        if (!DateTimeOffset.TryParse(asOf, out var parsedAsOf))
        {
            return BadRequest(new
            {
                parameter = "asOf",
                message = "asOf must be a valid date and time"
            });
        }

        if (olderThanHours < 1 || olderThanHours > 720)
        {
            return BadRequest(new
            {
                parameter = "olderThanHours",
                message = "olderThanHours parameter is invalid"
            });
        }

        if (limit < 1 || limit > 100)
        {
            return BadRequest(new
            {
                parameter = "limit",
                message = "Limit value is invalid"
            });
        }

        var result = await service.GetOverdueParcelsAsync(
            hubId,
            parsedAsOf,
            olderThanHours,
            limit);

        if (result is null)
        {
            return NotFound(new
            {
                message = $"Hub {hubId} was not found"
            });
        }

        return Ok(result);
    }
}