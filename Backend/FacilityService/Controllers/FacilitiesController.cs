using FacilityService.DTOs.FacilityDTOs;
using FacilityService.Services;
using Microsoft.AspNetCore.Mvc;

namespace FacilityService.Controllers;

[ApiController]
[Route("facility")]
public class FacilitiesController : ControllerBase
{
    private readonly IMyFacilityService _facilityService;
    private readonly ITokenAccessor _tokenAccessor;

    public FacilitiesController(IMyFacilityService facilityService, ITokenAccessor tokenAccessor)
    {
        _facilityService = facilityService;
        _tokenAccessor = tokenAccessor;
    }

    
    [HttpGet("getUserId")]
    public async Task<IActionResult> Get()
    {
        return Ok(_tokenAccessor.GetUserId());
    }
    
    [HttpGet("{id}")]
    public async Task<IActionResult> GetByIdAsync([FromRoute] Guid id)
    {
        if (_tokenAccessor.GetUserId() is not Guid userId) return Unauthorized();
        GetFacilityDTO? getFacilityDTO = await _facilityService.GetByIdAsync(id, userId);
        if (getFacilityDTO is null) return NotFound();
        return Ok(getFacilityDTO);
    }

    [HttpGet("")]
    public async Task<IActionResult> GetAllAsync()
    {
        if (_tokenAccessor.GetUserId() is not Guid userId) return Unauthorized();
        return Ok(await _facilityService.GetAllAsync(userId));
    }

    [HttpGet("owner")]
    public async Task<IActionResult> GetByOwnerAsync()
    {
        Guid? ownerId = _tokenAccessor.GetUserId();
        if (ownerId is null) return Unauthorized();

        return Ok(await _facilityService.GetByOwnerAsync(ownerId.Value));
    }
    
    [HttpPost("")]
    public async Task<IActionResult> CreateAsync([FromForm] PostFacilityDTO postFacilityDTO)
    {
        Guid? ownerId = _tokenAccessor.GetUserId();
        if (ownerId is null) return Unauthorized();
        return Ok(await _facilityService.CreateAsync(postFacilityDTO, ownerId.Value));
    }
    
    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] Guid id, [FromForm] PutFacilityDTO putFacilityDTO)
    {
        Guid? ownerId = _tokenAccessor.GetUserId();
        if (ownerId is null) return Unauthorized();

        bool isSuccessful = await _facilityService.UpdateAsync(id, ownerId.Value, putFacilityDTO);
        if (isSuccessful) return NoContent();
        return NotFound();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> RemoveAsync([FromRoute] Guid id)
    {
        if (_tokenAccessor.GetUserId() is not Guid ownerId) return Unauthorized();
        return await _facilityService.RemoveAsync(id, ownerId) ? NoContent() : NotFound();
    }

    [HttpPost("{facilityId}/appoint-renter/{renterId}")]
    public async Task<IActionResult> AppointRenterAsync([FromRoute] Guid facilityId, [FromRoute] Guid renterId)
    {
        if (_tokenAccessor.GetUserId() is not Guid ownerId) return Unauthorized();
        bool isSuccessful = await _facilityService.AppointRenter(facilityId, renterId, ownerId);
        if (!isSuccessful) return NotFound();

        return NoContent();
    }

    [HttpPost("{facilityId}/remove-renter")]
    public async Task<IActionResult> RemoveRenterAsync([FromRoute] Guid facilityId)
    {
        if (_tokenAccessor.GetUserId() is not Guid ownerId) return Unauthorized();
        return await _facilityService.RemoveRenter(facilityId, ownerId) ? NoContent() : NotFound();
    }
}