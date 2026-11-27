using Grpc.Core;
using GrpcContracts.Protos;

namespace Backend.Services;
public class FacilityGrpcClient : IFacilityClient
{
    private readonly FacilityGrpc.FacilityGrpcClient _client;

    public FacilityGrpcClient(FacilityGrpc.FacilityGrpcClient client)
    {
        _client = client;
    }

    public async Task<bool> CheckOwner(Guid userId, Guid facilityId)
    {
       try
        {
            var response = await _client.CheckOwnerAsync(new CheckOwnerRequest
            {
                UserId = userId.ToString(),
                FacilityId = facilityId.ToString()
            });

            return response.Answer;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.PermissionDenied)
        {
            return false;
        }
    }
}