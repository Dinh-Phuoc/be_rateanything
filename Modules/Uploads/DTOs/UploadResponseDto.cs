namespace Modules.Uploads.DTOs;

public class UploadResponseDto
{
    public required string Url { get; set; }
    public required double Width { get; set; }
    public required double Height { get; set; }
    public required string Name { get; set; }
    public required string HashImage { get; set; }

    public required string PublicId { get; set; }
}