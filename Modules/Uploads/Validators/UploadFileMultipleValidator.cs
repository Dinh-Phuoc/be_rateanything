using FluentValidation;
using Modules.Uploads.DTOs;
using Shared.Constants;
namespace Modules.Uploads.Validators;

public class UploadMultipleFilesDtoValidator
    : AbstractValidator<UploadMultipleFilesDto>
{
    public UploadMultipleFilesDtoValidator()
    {
        RuleFor(x => x.Files)
            .NotEmpty()
            .WithMessage("Vui lòng chọn ít nhất một file.");

        RuleFor(x => x.Files)
            .Must(files => files.Length <= Constants.MAX_FILE_UPLOAD)
            .WithMessage($"Chỉ được upload tối đa {Constants.MAX_FILE_UPLOAD} file.");

        RuleForEach(x => x.Files)
            .Must(file => file.Length > 0)
            .WithMessage("File không được rỗng.");

        RuleForEach(x => x.Files)
            .Must(file => file.Length <= Constants.MAX_FILE_SIZE)
            .WithMessage($"Mỗi file không được vượt quá {Constants.MAX_FILE_SIZE_MB} MB.");

        RuleForEach(x => x.Files)
            .Must(file =>
                Constants.ALLOWED_MIME_TYPES.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Chỉ hỗ trợ {string.Join(", ", Constants.ALLOWED_MIME_TYPES)}.");
    }
}