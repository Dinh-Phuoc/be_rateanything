using FluentValidation;
using Modules.Uploads.DTOs;
using Shared.Constants;

public class UploadFileDtoValidator
    : AbstractValidator<UploadFileDto>
{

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
                file.Length <= Constants.MAX_FILE_SIZE)
            .WithMessage($"Kích thước file tối đa là {Constants.MAX_FILE_SIZE_MB} MB.");

        RuleFor(x => x.File)
            .Must(file =>
                file is not null &&
                Constants.ALLOWED_MIME_TYPES.Contains(
                    file.ContentType,
                    StringComparer.OrdinalIgnoreCase))
            .WithMessage($"Chỉ hỗ trợ {string.Join(", ", Constants.ALLOWED_MIME_TYPES)}.");

        RuleFor(x => x.File)
            .Must(file =>
            {
                if (file is null)
                    return false;

                var extension = Path.GetExtension(file.FileName);

                return Constants.ALLOWED_EXTENSIONS.Contains(
                    extension,
                    StringComparer.OrdinalIgnoreCase);
            })
            .WithMessage("Định dạng file không được hỗ trợ.");
    }
}