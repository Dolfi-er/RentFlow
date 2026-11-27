using Backend.DTOs;
using Backend.Share;

namespace Backend.Services;

public class InviteService : IInviteService
{
    private readonly IFacilityClient _facilityClient;
    private readonly ITokenAccessor _tokenAccessor;
    public InviteService(IFacilityClient facilityClient, ITokenAccessor tokenAccessor)
    {
        _facilityClient = facilityClient;
        _tokenAccessor = tokenAccessor;
    }
    public Task<Result<bool>> AcceptInvite(AcceptInvite acceptInvite)
    {
        throw new NotImplementedException();
    }

    public async Task<Result<string>> CreateInvite(CreateInvite createInvite)
    {
        Guid? userId =  _tokenAccessor.GetUserId();
        if(userId is null)  return Result<string>.Error(ErrorCode.InvalidAccessToken);
        return Result<string>.Success((await _facilityClient.CheckOwner(userId.Value,createInvite.FacilityId)).ToString());
    }
}