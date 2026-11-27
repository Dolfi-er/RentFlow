using Grpc.Core;
using GrpcContracts.Protos;
using FacilityService.Repositories;
using FacilityService.Models.Entities;

public class FacilityGrpcService : FacilityGrpc.FacilityGrpcBase
{
    private readonly IFacilityRepository _facilityRepository;
    public FacilityGrpcService(IFacilityRepository facilityRepository)
    {
        _facilityRepository = facilityRepository;
    }
    public override async Task<CheckOwnerResponse> CheckOwner(CheckOwnerRequest request,ServerCallContext context)
    {
        var userId = Guid.Parse(request.UserId);
        var facilityId =Guid.Parse(request.FacilityId);
        List<FacilityEntity> entities =await _facilityRepository.GetAllAsync(userId);
        if(entities.Any(f => f.Id == facilityId)) return new CheckOwnerResponse(){Answer =true};
        throw new RpcException(new Status(StatusCode.PermissionDenied,"You are not the owner"));
    }
}