using FluentValidation;
using Modules.Auth.DTOs;

public class RegisterValidator : AbstractValidator<RegisterDto>
{
    public RegisterValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .WithMessage("Tên tài khoản không được để trống")
            .MinimumLength(3)
            .WithMessage("Tên tài khoản phải có ít nhất 3 ký tự");

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessage("Email không được để trống")
            .EmailAddress()
            .WithMessage("Email không hợp lệ");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Mật khẩu không được để trống")
            .MinimumLength(8)
            .WithMessage("Mật khẩu phải có ít nhất 8 ký tự");
    }
}