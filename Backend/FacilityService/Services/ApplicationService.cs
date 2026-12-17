using FacilityService.DTOs.ApplicationDTOs;
using FacilityService.Extensions.ExtensionsDTO;
using FacilityService.Repositories;

namespace FacilityService.Services;

public class ApplicationService(
    IApplicationRepository applications,
    IFacilityRepository facilities,
    IFileService files,
    IConfiguration configuration) : IApplicationService
{
    private readonly string _baseFileURL = configuration["FileEndpointBase"]!;

    public async Task<List<GetApplicationDTO>> GetAllAsync(Guid userId) =>
        (await applications.GetAllAsync(userId)).Select(a => a.ToDTO(_baseFileURL)).ToList();

    public async Task<Guid?> CreateAsync(PostApplicationDTO dto, Guid ownerId, CancellationToken cancellationToken)
    {
        if (!await facilities.IsOwnerAsync(dto.FacilityId, ownerId, cancellationToken) ||
            !await files.CanAttach(dto.DocumentId, ownerId)) return null;

        return await applications.CreateAsync(dto.ToEntity());
    }

    public Task<bool> RemoveAsync(Guid id, Guid ownerId) => applications.RemoveAsync(id, ownerId);
}
