using FacilityService.DTOs.ApplicationDTOs;
using FacilityService.Services;
using Microsoft.AspNetCore.Mvc;

namespace FacilityService.Controllers;

[ApiController]
[Route("applications")]
public class ApplicationsController(IApplicationService applications, ITokenAccessor tokens) : ControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> GetAllAsync()
    {
        if (tokens.GetUserId() is not Guid userId) return Unauthorized();
        return Ok(await applications.GetAllAsync(userId));
    }

    [HttpPost("")]
    public async Task<IActionResult> CreateAsync([FromBody] PostApplicationDTO dto, CancellationToken cancellationToken)
    {
        if (tokens.GetUserId() is not Guid ownerId) return Unauthorized();
        var id = await applications.CreateAsync(dto, ownerId, cancellationToken);
        return id is Guid applicationId ? Ok(applicationId) : NotFound();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveAsync([FromRoute] Guid id)
    {
        if (tokens.GetUserId() is not Guid ownerId) return Unauthorized();
        return await applications.RemoveAsync(id, ownerId) ? NoContent() : NotFound();
    }
}
