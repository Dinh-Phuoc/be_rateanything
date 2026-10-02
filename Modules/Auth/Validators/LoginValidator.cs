namespace Modules.Auth.Validators;

using FluentValidation;
using Modules.Auth.DTOs;

public class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().WithMessage("Email không hợp lệ");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự");
    }
}