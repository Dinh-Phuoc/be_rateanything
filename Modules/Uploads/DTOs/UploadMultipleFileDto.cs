namespace Modules.Uploads.DTOs;

public class UploadMultipleFilesDto
{
    public IFormFile[] Files { get; set; } = default!;
}