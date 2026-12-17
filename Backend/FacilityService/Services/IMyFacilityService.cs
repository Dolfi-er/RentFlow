using FacilityService.DTOs.FacilityDTOs;

namespace FacilityService.Services;

public interface IMyFacilityService
{
    Task<bool> AppointRenter(Guid facilityId, Guid renterId, Guid ownerId);
    Task<Guid> CreateAsync(PostFacilityDTO postFacilityDTO, Guid ownerId);
    Task<List<GetFacilityDTO>> GetAllAsync(Guid userId);
    Task<GetFacilityDTO?> GetByIdAsync(Guid facilityId, Guid userId);
    Task<List<GetFacilityDTO>> GetByOwnerAsync(Guid ownerId);
    Task<bool> RemoveAsync(Guid facilityId, Guid ownerId);
    Task<bool> RemoveRenter(Guid facilityId, Guid ownerId);
    Task<bool> UpdateAsync(Guid updateFacilityId, Guid ownerId, PutFacilityDTO putFacilityDTO);
}
