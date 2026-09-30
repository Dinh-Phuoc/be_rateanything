using FluentValidation;
using Modules.Uploads.DTOs;
namespace Modules.Uploads.Validators;

public class UploadMultipleFilesDtoValidator
    : AbstractValidator<UploadMultipleFilesDto>
{
    private const int MaxFiles = 3;
    private const long MaxFileSize = 5 * 1024 * 1024;

    private static readonly string[] AllowedMimeTypes =
    [
        "image/jpeg",
        "image/png",
        "image/webp"
    ];

    public UploadMultipleFilesDtoValidator()
    {
        RuleFor(x => x.Files)
            .NotEmpty()
            .WithMessage("Vui lòng chọn ít nhất một file.");

        RuleFor(x => x.Files)
            .Must(files => files.Length <= MaxFiles)
            .WithMessage($"Chỉ được upload tối đa {MaxFiles} file.");

        RuleForEach(x => x.Files)
            .Must(file => file.Length > 0)
            .WithMessage("File không được rỗng.");

        RuleForEach(x => x.Files)
            .Must(file => file.Length <= MaxFileSize)
            .WithMessage("Mỗi file không được vượt quá 5 MB.");

        RuleForEach(x => x.Files)
            .Must(file =>
                AllowedMimeTypes.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            .WithMessage("Chỉ hỗ trợ JPG, PNG và WebP.");
    }
}