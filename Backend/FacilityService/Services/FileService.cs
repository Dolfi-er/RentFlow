using FacilityService.DTOs;
using FacilityService.Repositories;
using MongoDB.Bson;

namespace FacilityService.Services;

public class FileService(IFileRepository files, IApplicationRepository applications) : IFileService
{
    public Task<ObjectId> Upload(Stream stream, string fileName, Guid? ownerId = null) =>
        files.UploadAsync(stream, fileName, ownerId);

    public async Task<FileDownloadResult?> Download(ObjectId fileId, Guid userId)
    {
        var access = await applications.GetDocumentAccessAsync(fileId);
        var canRead = access.Count > 0
            ? access.All(link => link.OwnerId == userId || link.RenterId == userId)
            : await files.IsOwnedByAsync(fileId, userId);
        return canRead ? await files.DownloadAsync(fileId.ToString()) : null;
    }

    public async Task<bool> Remove(ObjectId fileId, Guid ownerId)
    {
        var access = await applications.GetDocumentAccessAsync(fileId);
        var canRemove = access.Count > 0
            ? access.All(link => link.OwnerId == ownerId)
            : await files.IsOwnedByAsync(fileId, ownerId);
        if (!canRemove || !await files.Remove(fileId.ToString())) return false;

        if (access.Count > 0)
            await applications.RemoveDocumentLinksAsync(fileId, ownerId);
        return true;
    }

    public async Task RemoveAttached(ObjectId fileId, Guid facilityId, Guid ownerId)
    {
        var access = await applications.GetDocumentAccessAsync(fileId);
        if (access.Count > 0 && access.All(link => link.FacilityId == facilityId && link.OwnerId == ownerId))
            await files.Remove(fileId.ToString());
    }

    public async Task<bool> CanAttach(ObjectId fileId, Guid ownerId) =>
        await files.IsOwnedByAsync(fileId, ownerId) &&
        (await applications.GetDocumentAccessAsync(fileId)).Count == 0;
}
