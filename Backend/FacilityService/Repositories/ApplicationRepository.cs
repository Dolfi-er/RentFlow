using FacilityService.Models;
using FacilityService.Models.Entities;
using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;

namespace FacilityService.Repositories;

public class ApplicationRepository(Context context) : IApplicationRepository
{
    public Task<List<ApplicationEntity>> GetAllAsync(Guid userId) =>
        context.Applications.AsNoTracking()
            .Where(a => a.Facility!.OwnerId == userId || a.Facility.RenterId == userId)
            .ToListAsync();

    public Task<List<DocumentAccess>> GetDocumentAccessAsync(ObjectId documentId) =>
        context.Applications.Where(a => a.DocumentId == documentId)
            .Select(a => new DocumentAccess(a.FacilityId, a.Facility!.OwnerId, a.Facility.RenterId))
            .ToListAsync();

    public async Task<Guid> CreateAsync(ApplicationEntity applicationEntity)
    {
        await context.Applications.AddAsync(applicationEntity);
        await context.SaveChangesAsync();
        return applicationEntity.Id;
    }

    public async Task<bool> RemoveAsync(Guid applicationId, Guid ownerId) =>
        await context.Applications
            .Where(a => a.Id == applicationId && a.Facility!.OwnerId == ownerId)
            .ExecuteDeleteAsync() > 0;

    public Task RemoveDocumentLinksAsync(ObjectId documentId, Guid ownerId) =>
        context.Applications.Where(a => a.DocumentId == documentId && a.Facility!.OwnerId == ownerId)
            .ExecuteDeleteAsync();
}
