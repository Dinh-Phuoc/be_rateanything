// Modules/Uploads/Interfaces/IUploadService.cs
using Modules.Uploads.DTOs;
using Shared.Responses;

namespace Modules.Uploads.Interfaces;

public interface IUploadService
{
    Task<BaseResponse> CheckFileExistsAsync(CheckImageExistsDto dto);
    Task<BaseResponse> UploadAsync(UploadFileDto dto);
    Task<BaseResponse> UploadMultipleAsync(UploadMultipleFilesDto dto);
    Task<BaseResponse> DeleteAsync(string publicId);
}