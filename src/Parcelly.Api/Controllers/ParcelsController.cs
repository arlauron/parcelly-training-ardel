using Microsoft.AspNetCore.Mvc;
using Parcelly.Api.Data.Entities;
using Parcelly.Api.Dtos;
using Parcelly.Api.Services;

namespace Parcelly.Api.Controllers;

[ApiController]
[Route("parcels")]
public class ParcelsController(IParcelService service) : ControllerBase
{
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ParcelDto>> Get(long id)
    {
        var parcel = await service.GetAsync(id);
        return parcel is null ? NotFound() : Ok(parcel);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Parcel parcel)
    {
        try
        {
            var created = await service.CreateAsync(parcel);
            return Ok(created);
        }
        catch (Exception ex)
        {
            return StatusCode(500, ex.ToString());
        }
    }

    [HttpPost("{id:long}/assign")]
    public async Task<ActionResult<ParcelDto>> Assign(long id, AssignRequest request) =>
        Ok(await service.AssignAsync(id, request.CourierId));

    [HttpGet("{id:long}/label")]
    public async Task<IActionResult> Label(long id)
    {
        var label = await service.GetLabelAsync(id);
        return label is null ? NotFound() : Content(label, "text/plain");
    }
}
