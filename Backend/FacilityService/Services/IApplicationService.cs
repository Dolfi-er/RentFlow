using FacilityService.DTOs.ApplicationDTOs;

namespace FacilityService.Services;

public interface IApplicationService
{
    Task<Guid?> CreateAsync(PostApplicationDTO postApplicationDTO, Guid ownerId, CancellationToken cancellationToken);
    Task<List<GetApplicationDTO>> GetAllAsync(Guid userId);
    Task<bool> RemoveAsync(Guid id, Guid ownerId);
}
