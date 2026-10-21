namespace Modules.Auth.Validators;

using FluentValidation;
using Modules.Auth.DTOs;

public class GoogleLoginDtoValidator : AbstractValidator<GoogleLoginDto>
{
    public GoogleLoginDtoValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty();
    }
}