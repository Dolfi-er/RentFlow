using Grpc.Core;
using GrpcContracts.Protos;
using FacilityService.Repositories;

public class FacilityGrpcService : FacilityGrpc.FacilityGrpcBase
{
    private readonly IFacilityRepository _facilityRepository;
    public FacilityGrpcService(IFacilityRepository facilityRepository)
    {
        _facilityRepository = facilityRepository;
    }
    public override async Task<CheckOwnerResponse> CheckOwner(CheckOwnerRequest request,ServerCallContext context)
    {
        if (!Guid.TryParse(request.UserId, out var userId) || !Guid.TryParse(request.FacilityId, out var facilityId))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "UserId and FacilityId must be GUIDs."));

        var isOwner = await _facilityRepository.IsOwnerAsync(facilityId, userId, context.CancellationToken);
        return new CheckOwnerResponse { Answer = isOwner };
    }
}
