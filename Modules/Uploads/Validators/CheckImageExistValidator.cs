using FluentValidation;
using Modules.Uploads.DTOs;
namespace Modules.Uploads.Validators;

public class CheckImageExistsValidator
    : AbstractValidator<CheckImageExistsDto>
{
    public CheckImageExistsValidator()
    {
        RuleFor(x => x.HashImages)
            .NotEmpty()
            .WithMessage("Danh sách hash không được rỗng.");

        RuleFor(x => x.HashImages)
            .Must(x => x.Length <= 3)
            .WithMessage("Chỉ được kiểm tra tối đa 3 file.");

        RuleForEach(x => x.HashImages)
            .NotEmpty()
            .WithMessage("Hash không được rỗng.");

        RuleForEach(x => x.HashImages)
            .Matches("^[a-fA-F0-9]{64}$")
            .WithMessage("Hash SHA-256 không hợp lệ.");
    }
}