using FacilityService.DTOs;
using FacilityService.Services;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;

namespace FacilityService.Controllers;

[ApiController]
[Route("file")]
public class FileController : ControllerBase
{
    private readonly IFileService _fileService;
    private readonly ITokenAccessor _tokenAccessor;

    public FileController(IFileService fileService, ITokenAccessor tokenAccessor)
    {
        _fileService = fileService;
        _tokenAccessor = tokenAccessor;
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (_tokenAccessor.GetUserId() is not Guid ownerId) return Unauthorized();
        if (file == null || file.Length == 0) return BadRequest("File is empty");

        using Stream stream = file.OpenReadStream();
        ObjectId objectId = await _fileService.Upload(stream, file.FileName, ownerId);

        return Ok(objectId.ToString());
    }

    [HttpGet("download/{id}")]
    public async Task<IActionResult> Download([FromRoute] string id)
    {
        if (_tokenAccessor.GetUserId() is not Guid userId) return Unauthorized();
        if (!ObjectId.TryParse(id, out var documentId)) return NotFound();
        FileDownloadResult? result = await _fileService.Download(documentId, userId);
        if (result == null) return NotFound();
        return File(result.Stream, result.ContentType, result.FileName);
    }

    [HttpDelete("remove/{id}")]
    public async Task<IActionResult> Remove([FromRoute] string id)
    {
        if (_tokenAccessor.GetUserId() is not Guid ownerId) return Unauthorized();
        if (!ObjectId.TryParse(id, out var documentId)) return NotFound();
        bool successfully = await _fileService.Remove(documentId, ownerId);
        if (!successfully) return NotFound();
        return Ok();
    }
}