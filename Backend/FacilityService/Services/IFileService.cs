using FacilityService.DTOs;
using MongoDB.Bson;

namespace FacilityService.Services;

public interface IFileService
{
    Task<FileDownloadResult?> Download(ObjectId fileId, Guid userId);
    Task<bool> Remove(ObjectId fileId, Guid ownerId);
    Task RemoveAttached(ObjectId fileId, Guid facilityId, Guid ownerId);
    Task<bool> CanAttach(ObjectId fileId, Guid ownerId);
    Task<ObjectId> Upload(Stream stream, string fileName, Guid? ownerId = null);
}
