using AuthAPI.Dto.Auth;
using FluentValidation;

namespace AuthAPI.Validators
{
    public class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
    {
        public RefreshTokenRequestValidator()
        {
            RuleFor(x => x.Token)
                .NotEmpty().WithMessage("Refresh token is required");
        }
    }
}