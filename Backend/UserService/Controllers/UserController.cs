using System.Runtime.CompilerServices;
using Backend.DTOs;
using Backend.Services;
using Backend.Share;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace Backend.Controllers;

[ApiController]
[Route("user")]
public class UserController : ControllerBase
{
    private readonly IUserService _service;
    private readonly IFacilityClient _facilityClient;
    private readonly ITokenAccessor _tokenAccessor;

    public UserController(IUserService service, IFacilityClient facilityClient, ITokenAccessor tokenAccessor)
    {
        _service = service;
        _facilityClient = facilityClient;
        _tokenAccessor = tokenAccessor;
    }

    [HttpGet("facilities/{facilityId:guid}/ownership")]
    [GatewayAuthorize]
    public async Task<IActionResult> CheckFacilityOwnership([FromRoute] Guid facilityId, CancellationToken cancellationToken)
    {
        var userId = _tokenAccessor.GetUserId();
        if (userId is null)
            return Result<bool>.Error(ErrorCode.InvalidAccessToken).ToHttpResult();

        try
        {
            var isOwner = await _facilityClient.CheckOwner(userId.Value, facilityId, cancellationToken);
            return Result<bool>.Success(isOwner).ToHttpResult();
        }
        catch (RpcException exception) when (exception.StatusCode is Grpc.Core.StatusCode.Unavailable or Grpc.Core.StatusCode.DeadlineExceeded)
        {
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Сервис объектов временно недоступен.");
        }
    }

    [HttpGet("{id}")]
    [GatewayAuthorize]
    public async Task<IActionResult> GetUserById([FromRoute] Guid id)
    {
        var result =await _service.GetUser(id);
        return result.ToHttpResult();
    }

    [HttpPut("")]
    [GatewayAuthorize]
    public async Task<IActionResult> UpdateUserInfo([FromBody] PutUserInfo putUserInfo)
    {
        var result = await _service.UpdateUserInfo(putUserInfo);
        return result.ToHttpResult();
    }

}
