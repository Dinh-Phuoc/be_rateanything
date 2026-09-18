namespace Modules.Auth.Validators;

using FluentValidation;
using Modules.Auth.DTOs;

public class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(x => x.UserName).NotEmpty().MinimumLength(3).WithMessage("Tên tài khoản phải có ít nhất 3 ký tự");
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8).WithMessage("Mật khẩu phải có ít nhất 8 ký tự");
    }
}