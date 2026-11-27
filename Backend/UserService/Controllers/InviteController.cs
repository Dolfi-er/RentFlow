using Backend.DTOs;
using Backend.Services;
using Backend.Share;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("invite/")]
public class InviteController : ControllerBase
{
    private readonly IInviteService _inviteService;
    public InviteController(IInviteService inviteService)
    {
        _inviteService = inviteService;
    }
    [HttpPost()]
    public async  Task<IActionResult> Get([FromBody] CreateInvite createInvite)
    {
        return (await _inviteService.CreateInvite(createInvite)).ToHttpResult();
    }
}