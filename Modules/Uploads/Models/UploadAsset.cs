namespace Modules.Uploads.Models;

public class UploadedAsset
{
    public Guid Id { get; set; }
    public required string PublicId { get; set; }
    public required string UserId { get; set; }
    public required string Url { get; set; }
    public required string HashImage { get; set; }
    public required string Name { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public DateTime CreatedAt { get; set; }
}