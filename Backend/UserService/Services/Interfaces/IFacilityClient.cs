namespace Backend.Services;
public interface IFacilityClient
{
    Task<bool> CheckOwner(Guid userId, Guid facilityId, CancellationToken cancellationToken = default);
}
