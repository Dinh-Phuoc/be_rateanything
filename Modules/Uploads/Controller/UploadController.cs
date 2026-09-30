using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Uploads.DTOs;
using Modules.Uploads.Interfaces;

namespace Modules.Uploads.Controllers;

[ApiController]
[Authorize]
[Route("/uploads")]
public class UploadController : ControllerBase
{
    private readonly IUploadService _uploadService;

    public UploadController(IUploadService uploadService)
    {
        _uploadService = uploadService;
    }

    [HttpPost("single")]
    public async Task<IActionResult> UploadSingle([FromForm] UploadFileDto dto)
    {
        var response = await _uploadService.UploadAsync(dto);
        return response.ToActionResult();
    }

    [HttpPost("multiple")]
    public async Task<IActionResult> UploadMultiple([FromForm] UploadMultipleFilesDto dto)
    {
        var response = await _uploadService.UploadMultipleAsync(dto);
        return response.ToActionResult();
    }

    [HttpPost("check-exists")]
    public async Task<IActionResult> CheckImageExists([FromBody] CheckImageExistsDto dto)
    {
        var response = await _uploadService.CheckFileExistsAsync(dto);
        return response.ToActionResult();
    }
}