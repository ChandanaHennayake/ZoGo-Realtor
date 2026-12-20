using FluentValidation;
using zogo.Application.DTOs.AgentApplications;

namespace zogo.Application.Validators.AgentApplications;

public sealed class SubmitAgentApplicationRequestValidator : AbstractValidator<SubmitAgentApplicationRequest>
{
    // Old NIC: 9 digits + V/X; new NIC: 12 digits.
    private const string NicPattern = "^([0-9]{9}[VvXx]|[0-9]{12})$";
    // Sri Lankan mobile/landline, local (0XXXXXXXXX) or international (+94XXXXXXXXX).
    private const string PhonePattern = @"^(\+94|0)[0-9]{9}$";

    public SubmitAgentApplicationRequestValidator()
    {
        RuleFor(x => x.FirstName).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please enter your first name.")
            .MaximumLength(100).WithMessage("First name must be 100 characters or fewer.");
        RuleFor(x => x.LastName).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please enter your last name.")
            .MaximumLength(100).WithMessage("Last name must be 100 characters or fewer.");
        RuleFor(x => x.Email).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please enter your email address.")
            .MaximumLength(255).WithMessage("Email must be 255 characters or fewer.")
            .EmailAddress().WithMessage("Please enter a valid email address.");
        RuleFor(x => x.PhoneNumber).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please enter your mobile number.")
            .Must(p => System.Text.RegularExpressions.Regex.IsMatch(Normalize(p), PhonePattern))
            .WithMessage("Please enter a valid Sri Lankan phone number, e.g. 0771234567.");
        RuleFor(x => x.NicNumber)
            .Must(n => System.Text.RegularExpressions.Regex.IsMatch(n!.Trim(), NicPattern))
            .When(x => !string.IsNullOrWhiteSpace(x.NicNumber))
            .WithMessage("Please enter a valid NIC number (e.g. 199012345678 or 901234567V).");
        RuleFor(x => x.DistrictIds).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please choose at least one district you can cover.")
            .Must(d => d.Distinct().Count() <= 10).WithMessage("Please choose up to 10 districts.")
            .Must(d => d.All(id => id > 0)).WithMessage("Please choose valid districts.");
        RuleFor(x => x.CityId)
            .GreaterThan(0).When(x => x.CityId.HasValue).WithMessage("Please choose a valid city.");
        RuleFor(x => x.ExperienceYears)
            .InclusiveBetween(0, 60).When(x => x.ExperienceYears.HasValue)
            .WithMessage("Years of experience must be between 0 and 60.");
        RuleFor(x => x.Message)
            .MaximumLength(1000).WithMessage("Your message must be 1000 characters or fewer.");
        RuleFor(x => x.Password).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please choose a password.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters.")
            .MaximumLength(100).WithMessage("Password must be 100 characters or fewer.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one number.");
        RuleFor(x => x.AcceptTerms)
            .Equal(true).WithMessage("Please accept the agent terms to continue.");
    }

    public static string Normalize(string? phone) =>
        new string((phone ?? string.Empty).Where(c => char.IsDigit(c) || c == '+').ToArray());
}

public sealed class RejectAgentApplicationRequestValidator : AbstractValidator<RejectAgentApplicationRequest>
{
    public RejectAgentApplicationRequestValidator()
    {
        RuleFor(x => x.Reason).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please give a reason so the applicant knows why.")
            .MinimumLength(5).WithMessage("Please give a short reason (at least 5 characters).")
            .MaximumLength(500).WithMessage("Reason must be 500 characters or fewer.");
    }
}

public sealed class ApproveAgentApplicationRequestValidator : AbstractValidator<ApproveAgentApplicationRequest>
{
    public ApproveAgentApplicationRequestValidator()
    {
        RuleFor(x => x.CityId).GreaterThan(0).When(x => x.CityId.HasValue).WithMessage("Please choose a valid office city.");
        RuleFor(x => x.DistrictIds)
            .Must(d => d!.Count > 0).When(x => x.DistrictIds is not null)
            .WithMessage("Please assign at least one district.");
        RuleFor(x => x.Notes).MaximumLength(500).WithMessage("Notes must be 500 characters or fewer.");
    }
}
