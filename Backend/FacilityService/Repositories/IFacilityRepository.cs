using FacilityService.Models.Entities;

namespace FacilityService.Repositories;

public interface IFacilityRepository
{
    Task<Guid> CreateAsync(FacilityEntity facilityEntity);
    Task<List<FacilityEntity>> GetAllAsync(Guid userId, bool ownerOnly);
    Task<FacilityEntity?> GetByIdAsync(Guid facilityId);
    Task<bool> IsOwnerAsync(Guid facilityId, Guid userId, CancellationToken cancellationToken);
    Task RemoveApplications(FacilityEntity facilityEntity);
    Task RemoveAsync(Guid facilityId);
    Task<bool> SaveChangesAsync();
    Task<bool> UpdateAsync(FacilityEntity facilityEntity);
}
