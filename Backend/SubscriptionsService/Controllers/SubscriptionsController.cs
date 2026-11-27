using Microsoft.AspNetCore.Mvc;
using SubscriptionsService.DTOs.SubscriptionDTOs;
using SubscriptionsService.Services;

namespace SubscriptionsService.Controllers;

[ApiController]
[Route("subscriptions")]
public class SubscriptionsController : ControllerBase
{
    private readonly IMySubscriptionService _subscriptionService;
    private readonly ITokenAccessor _tokenAccessor;

    public SubscriptionsController(
        IMySubscriptionService subscriptionService,
        ITokenAccessor tokenAccessor)
    {
        _subscriptionService = subscriptionService;
        _tokenAccessor = tokenAccessor;
    }

    [HttpGet("")]
    public async Task<IActionResult> GetByUserAsync(
        [FromQuery] Guid? facilityId,
        [FromQuery] bool activeOnly = false)
    {
        Guid? userId = _tokenAccessor.GetUserId();
        if (userId is null) return Unauthorized();

        return Ok(await _subscriptionService.GetByUserAsync(
            userId.Value, facilityId, activeOnly));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetByIdAsync([FromRoute] Guid id)
    {
        Guid? userId = _tokenAccessor.GetUserId();
        if (userId is null) return Unauthorized();

        GetSubscriptionDTO? subscriptionDTO =
            await _subscriptionService.GetByIdAsync(id, userId.Value);

        if (subscriptionDTO is null) return NotFound();

        return Ok(subscriptionDTO);
    }

    [HttpPost("")]
    public async Task<IActionResult> CreateAsync(
        [FromBody] PostSubscriptionDTO postSubscriptionDTO)
    {
        Guid? userId = _tokenAccessor.GetUserId();
        if (userId is null) return Unauthorized();

        try
        {
            Guid subscriptionId = await _subscriptionService.CreateAsync(
                postSubscriptionDTO, userId.Value);

            return CreatedAtAction(
                nameof(GetByIdAsync),
                new { id = subscriptionId },
                new { Id = subscriptionId });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }

    [HttpPost("{id:guid}/renew")]
    public async Task<IActionResult> RenewAsync(
        [FromRoute] Guid id,
        [FromBody] RenewSubscriptionDTO renewSubscriptionDTO)
    {
        Guid? userId = _tokenAccessor.GetUserId();
        if (userId is null) return Unauthorized();

        try
        {
            Guid? newSubscriptionId = await _subscriptionService.RenewAsync(
                id, userId.Value, renewSubscriptionDTO);

            if (newSubscriptionId is null) return NotFound();

            return CreatedAtAction(
                nameof(GetByIdAsync),
                new { id = newSubscriptionId.Value },
                new { Id = newSubscriptionId.Value });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { Message = ex.Message });
        }
    }
}