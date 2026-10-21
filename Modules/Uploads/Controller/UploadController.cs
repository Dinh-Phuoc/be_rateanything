using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Modules.Uploads.DTOs;
using Modules.Uploads.Interfaces;
using Shared.Provider;

namespace Modules.Uploads.Controllers;

[ApiController]
[Authorize]
[Route("/uploads")]
public class UploadController : ControllerBase
{
    private readonly IUploadService _uploadService;
    private readonly AuthInfo _authInfo;

    public UploadController(IUploadService uploadService, ICurrentUserProvider currentUserProvider)
    {
        _uploadService = uploadService;
        _authInfo = currentUserProvider.AuthInfo;
    }

    [HttpPost("single")]
    public async Task<IActionResult> UploadSingle([FromForm] UploadFileDto dto)
    {
        var response = await _uploadService.UploadAsync(dto, _authInfo.CurrentUser.Id);
        return response.ToActionResult();
    }

    [HttpPost("multiple")]
    public async Task<IActionResult> UploadMultiple([FromForm] UploadMultipleFilesDto dto)
    {
        var response = await _uploadService.UploadMultipleAsync(dto, _authInfo.CurrentUser.Id);
        return response.ToActionResult();
    }

    [HttpPost("check-exists")]
    public async Task<IActionResult> CheckImageExists([FromBody] CheckImageExistsDto dto)
    {
        var response = await _uploadService.CheckFileExistsAsync(dto, _authInfo.CurrentUser.Id);
        return response.ToActionResult();
    }
}