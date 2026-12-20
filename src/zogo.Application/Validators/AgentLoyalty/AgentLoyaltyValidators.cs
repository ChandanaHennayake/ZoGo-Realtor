using FluentValidation;
using zogo.Application.DTOs.AgentLoyalty;

namespace zogo.Application.Validators.AgentLoyalty;

public sealed class SubmitAgentReviewRequestValidator : AbstractValidator<SubmitAgentReviewRequest>
{
    public SubmitAgentReviewRequestValidator()
    {
        RuleFor(x => x.Rating).InclusiveBetween(1, 5).WithMessage("Please choose a rating from 1 to 5 stars.");
        RuleFor(x => x.Comment).MaximumLength(500).WithMessage("Your comment must be 500 characters or fewer.");
        RuleFor(x => x).Must(x => x.VisitId.HasValue || x.TransactionId.HasValue)
            .WithName("VisitId").WithMessage("Please choose the visit or deal you are rating.");
    }
}

public sealed class UpdateAgentTierRequestValidator : AbstractValidator<UpdateAgentTierRequest>
{
    public UpdateAgentTierRequestValidator()
    {
        RuleFor(x => x.Name).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Tier name is required.")
            .MaximumLength(60).WithMessage("Tier name must be 60 characters or fewer.");
        RuleFor(x => x.BonusPercent).InclusiveBetween(0m, 5m)
            .WithMessage("Bonus must be between 0% and 5% of the selling amount.");
        RuleFor(x => x.SuggestedPoints).GreaterThanOrEqualTo(0).WithMessage("Suggested points can't be negative.");
        RuleFor(x => x.Color).Matches("^#[0-9A-Fa-f]{6}$").WithMessage("Colour must be a hex value like #D4A017.");
        RuleFor(x => x.Benefits).MaximumLength(500).WithMessage("Benefits must be 500 characters or fewer.");
    }
}

public sealed class AdjustAgentPointsRequestValidator : AbstractValidator<AdjustAgentPointsRequest>
{
    public AdjustAgentPointsRequestValidator()
    {
        RuleFor(x => x.Points).NotEqual(0).WithMessage("Enter a points amount (use a minus sign to remove points).")
            .InclusiveBetween(-10000, 10000).WithMessage("Adjust by at most 10,000 points at a time.");
        RuleFor(x => x.Note).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please add a note explaining the adjustment.")
            .MaximumLength(300).WithMessage("Note must be 300 characters or fewer.");
    }
}

public sealed class AgentPointsRulesValidator : AbstractValidator<AgentPointsRules>
{
    public AgentPointsRulesValidator()
    {
        RuleFor(r => r.VisitCompleted).InclusiveBetween(-1000, 1000).WithMessage("Visit completed points must be between -1000 and 1000.");
        RuleFor(r => r.DocumentsRequested).InclusiveBetween(-1000, 1000).WithMessage("Documents requested points must be between -1000 and 1000.");
        RuleFor(r => r.OfferSubmitted).InclusiveBetween(-1000, 1000).WithMessage("Offer submitted points must be between -1000 and 1000.");
        RuleFor(r => r.OfferAccepted).InclusiveBetween(-1000, 1000).WithMessage("Offer accepted points must be between -1000 and 1000.");
        RuleFor(r => r.SaleSettled).InclusiveBetween(-1000, 1000).WithMessage("Sale settled points must be between -1000 and 1000.");
        RuleFor(r => r.FiveStarReview).InclusiveBetween(-1000, 1000).WithMessage("5-star review points must be between -1000 and 1000.");
        RuleFor(r => r.FourStarReview).InclusiveBetween(-1000, 1000).WithMessage("4-star review points must be between -1000 and 1000.");
        RuleFor(r => r.ThreeStarReview).InclusiveBetween(-1000, 1000).WithMessage("3-star review points must be between -1000 and 1000.");
        RuleFor(r => r.LowReview).InclusiveBetween(-1000, 1000).WithMessage("1–2 star review points must be between -1000 and 1000.");
    }
}
