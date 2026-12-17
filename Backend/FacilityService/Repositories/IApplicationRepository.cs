using FacilityService.Models.Entities;
using MongoDB.Bson;

namespace FacilityService.Repositories;

public interface IApplicationRepository
{
    Task<Guid> CreateAsync(ApplicationEntity applicationEntity);
    Task<List<ApplicationEntity>> GetAllAsync(Guid userId);
    Task<List<DocumentAccess>> GetDocumentAccessAsync(ObjectId documentId);
    Task<bool> RemoveAsync(Guid applicationId, Guid ownerId);
    Task RemoveDocumentLinksAsync(ObjectId documentId, Guid ownerId);
}

public sealed record DocumentAccess(Guid FacilityId, Guid OwnerId, Guid? RenterId);
