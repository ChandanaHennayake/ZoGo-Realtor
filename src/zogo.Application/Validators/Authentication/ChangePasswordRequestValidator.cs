using FluentValidation;
using zogo.Application.DTOs.Authentication;

namespace zogo.Application.Validators.Authentication;

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Please enter your current password.");

        RuleFor(x => x.NewPassword).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please enter a new password.")
            .MinimumLength(8).WithMessage("New password must be at least 8 characters.")
            .MaximumLength(100).WithMessage("New password must be 100 characters or fewer.")
            .Matches("[A-Z]").WithMessage("New password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("New password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("New password must contain at least one number.");

        RuleFor(x => x)
            .Must(x => x.NewPassword != x.CurrentPassword)
            .When(x => !string.IsNullOrEmpty(x.NewPassword))
            .WithMessage("Your new password must be different from your current password.");
    }
}
