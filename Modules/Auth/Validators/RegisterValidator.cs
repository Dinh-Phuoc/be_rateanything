using FluentValidation;
using Modules.Auth.DTOs;

public class RegisterValidator : AbstractValidator<RegisterDto>
{
    public RegisterValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty()
            .WithMessage("Tên người dùng không được để trống")
            .MinimumLength(5)
            .WithMessage("Tên người dùng phải có ít nhất 5 ký tự")
            .MaximumLength(50)
            .WithMessage("Tên người dùng không được vượt quá 50 ký tự")
            .Matches(@"^[a-zA-Z0-9_.@]+$")
            .WithMessage("Tên người dùng chỉ được chứa chữ cái, số, dấu gạch dưới (_), dấu chấm (.) và @");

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