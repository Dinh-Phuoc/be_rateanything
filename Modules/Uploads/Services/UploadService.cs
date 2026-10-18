// Modules/Uploads/Services/UploadService.cs
using System.Runtime.Intrinsics.Arm;
using System.Security.Cryptography;
using System.Threading.Tasks;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.EntityFrameworkCore;
using Modules.Uploads.DTOs;
using Modules.Uploads.Interfaces;
using Modules.Uploads.Models;
using Shared.Data;
using Shared.Responses;

namespace Modules.Uploads.Services;

public class UploadService : IUploadService
{
    private readonly Cloudinary _cloudinary;
    private readonly AppDbContext _context;
    private readonly ILogger<UploadService> _logger;
    private const string UploadFolder = "rate_anything";

    public UploadService(Cloudinary cloudinary, AppDbContext context, ILogger<UploadService> logger)
    {
        _cloudinary = cloudinary;
        _context = context;
        _logger = logger;
    }

    public async Task<BaseResponse> CheckFileExistsAsync(CheckImageExistsDto dto, string userId)
    {
        try
        {
            var assets = await _context.UploadedAssets
                        .Where(file => dto.HashImages.Contains(file.HashImage))
                        .ToListAsync();

            if (assets.Count == 0)
            {
                return ApiResponse.Success(new List<UploadResponseDto>(), "Kiểm tra file thành công");
            }

            return ApiResponse.Success(assets.Select(MapToResponse).ToList(), "Kiểm tra file thành công");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to check file exists");
            return ApiResponse.Error<BaseResponse>("Kiểm tra file thất bại, vui lòng thử lại sau");
        }
    }

    public async Task<BaseResponse> UploadAsync(UploadFileDto dto, string userId)
    {
        try
        {
            var asset = await UploadFileAsync(dto.File, userId);

            if (asset is null)
                return ApiResponse.Error<BaseResponse>("Upload thất bại");

            _context.UploadedAssets.Add(asset);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "File uploaded: {PublicId}",
                asset.PublicId
            );

            return ApiResponse.Success(
                MapToResponse(asset),
                "Upload thành công"
            );
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to upload file");
            return ApiResponse.Error<BaseResponse>("Upload thất bại, vui lòng thử lại sau");
        }
    }
    public async Task<BaseResponse> UploadMultipleAsync(UploadMultipleFilesDto dto, string userId)
    {
        try
        {
            var assets = new List<UploadedAsset>();

            foreach (var file in dto.Files)
            {
                var asset = await UploadFileAsync(file, userId);

                if (asset is null)
                {
                    return ApiResponse.Error<BaseResponse>($"Upload thất bại cho file '{file.FileName}'");
                }

                assets.Add(asset);
            }

            _context.UploadedAssets.AddRange(assets);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "{Count} files uploaded successfully",
                assets.Count
            );

            return ApiResponse.Success(
                assets.Select(MapToResponse).ToList(),
                "Upload thành công"
            );
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to upload multiple files");
            return ApiResponse.Error<BaseResponse>("Upload thất bại, vui lòng thử lại sau");
        }
    }
    public async Task<BaseResponse> DeleteAsync(string publicId, string userId)
    {
        try
        {
            var result = await _cloudinary.DestroyAsync(new DeletionParams(publicId));

            if (result.Result != "ok" && result.Result != "not found")
            {
                _logger.LogWarning("Failed to delete asset {PublicId}: {Result}", publicId, result.Result);
                return ApiResponse.Error<BaseResponse>("Không thể xoá file");
            }

            var asset = await _context.UploadedAssets.FirstOrDefaultAsync(a => a.PublicId == publicId);
            if (asset is not null)
            {
                _context.UploadedAssets.Remove(asset);
                await _context.SaveChangesAsync();
            }

            return ApiResponse.Success("Xoá file thành công");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Failed to delete asset {PublicId}", publicId);
            return ApiResponse.Error<BaseResponse>("Không thể xoá file");
        }
    }

    private async Task<UploadedAsset?> UploadFileAsync(IFormFile file, string userId)
    {
        await using var stream = file.OpenReadStream();

        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Folder = UploadFolder,
        };



        var result = await _cloudinary.UploadAsync(uploadParams);

        if (result.Error is not null)
        {
            _logger.LogError(
                "Cloudinary upload failed for {FileName}: {Error}",
                file.FileName,
                result.Error.Message
            );

            return null;
        }

        var hashImage = await GenerateHashImage(file);

        return new UploadedAsset
        {
            Id = Guid.NewGuid(),
            PublicId = result.PublicId,
            Url = result.SecureUrl.ToString(),
            Width = result.Width,
            Height = result.Height,
            Name = file.FileName,
            UserId = userId,
            HashImage = hashImage,
            CreatedAt = DateTime.UtcNow,
        };
    }

    private static UploadResponseDto MapToResponse(UploadedAsset asset)
    {
        return new UploadResponseDto
        {
            Url = asset.Url,
            Width = asset.Width,
            Height = asset.Height,
            Name = asset.Name,
            HashImage = asset.HashImage,
            PublicId = asset.PublicId,
        };
    }
    private async Task<string> GenerateHashImage(IFormFile file)
    {
        await using var stream = file.OpenReadStream();
        var hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexStringLower(hash);
    }
}