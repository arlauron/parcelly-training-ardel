using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Parcelly.Api.Dtos;
using Parcelly.Api.Services;

namespace Parcelly.Api.Controllers;

[ApiController]
[Route("couriers")]
public class CouriersController(IParcelService service) : ControllerBase
{
    /// <summary>Dispatcher board: a courier's open parcels, oldest first, grouped by service level.</summary>
    [HttpGet("{courierId:int}/board")]
    public async Task<ActionResult<CourierBoardDto>> Board(
        int courierId, int pageSize = 50, string? cursor = null)
    {
        if (pageSize is < 1 or > 100)
            return BadRequest("pageSize must be between 1 and 100.");

        BoardCursor? position = null;
        if (cursor is null) return Ok(await service.GetCourierBoardAsync(courierId, pageSize, position));
        try
        {
            var bytes = WebEncoders.Base64UrlDecode(cursor);
            position = JsonSerializer.Deserialize<BoardCursor>(bytes);
        }
        catch (Exception ex) when (ex is FormatException or JsonException)
        {
            return BadRequest("Invalid board cursor.");
        }

        if (position is null || position.CreatedAt == default || position.ParcelId <= 0)
            return BadRequest("Invalid board cursor.");

        return Ok(await service.GetCourierBoardAsync(courierId, pageSize, position));
    }
}
