using FluentValidation;
using Modules.Uploads.DTOs;

public class UploadFileDtoValidator
    : AbstractValidator<UploadFileDto>
{
    private static readonly string[] AllowedMimeTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    private static readonly string[] AllowedExtensions =
    [
        ".jpg",
        ".jpeg",
        ".png",
        ".webp"
    ];

    private const long MaxFileSize = 5 * 1024 * 1024;

    public UploadFileDtoValidator()
    {
        RuleFor(x => x.File)
            .NotNull()
            .WithMessage("Vui lòng chọn file.");

        RuleFor(x => x.File)
            .Must(file => file is not null && file.Length > 0)
            .WithMessage("File không được rỗng.");

        RuleFor(x => x.File)
            .Must(file =>
                file is not null &&
                file.Length <= MaxFileSize)
            .WithMessage("Kích thước file tối đa là 5 MB.");

        RuleFor(x => x.File)
            .Must(file =>
                file is not null &&
                AllowedMimeTypes.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            .WithMessage("Chỉ hỗ trợ JPG, PNG và WebP.");

        RuleFor(x => x.File)
            .Must(file =>
            {
                if (file is null)
                    return false;

                var extension = Path.GetExtension(file.FileName);

                return AllowedExtensions.Contains(
                    extension,
                    StringComparer.OrdinalIgnoreCase);
            })
            .WithMessage("Định dạng file không được hỗ trợ.");
    }
}