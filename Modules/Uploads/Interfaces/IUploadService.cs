// Modules/Uploads/Interfaces/IUploadService.cs
using Modules.Uploads.DTOs;
using Shared.Responses;

namespace Modules.Uploads.Interfaces;

public interface IUploadService
{
    Task<BaseResponse> CheckFileExistsAsync(CheckImageExistsDto dto, string userId);
    Task<BaseResponse> UploadAsync(UploadFileDto dto, string userId);
    Task<BaseResponse> UploadMultipleAsync(UploadMultipleFilesDto dto, string userId);
    Task<BaseResponse> DeleteAsync(string publicId, string userId);
}