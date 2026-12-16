using Microsoft.AspNetCore.Mvc;
using Parcelly.Api.Dtos;
using Parcelly.Api.Services;

namespace Parcelly.Api.Controllers;

[ApiController]
[Route("couriers")]
public class CouriersController(IParcelService service) : ControllerBase
{
    /// <summary>Dispatcher board: a courier's open parcels, oldest first, grouped by service level.</summary>
    [HttpGet("{courierId:int}/board")]
    public async Task<ActionResult<CourierBoardDto>> Board(int courierId, int page = 1, int pageSize = 50) =>
        Ok(await service.GetCourierBoardAsync(courierId, page, pageSize));
}
