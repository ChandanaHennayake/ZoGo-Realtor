using FluentValidation;
using zogo.Application.DTOs.Admin;

namespace zogo.Application.Validators.Admin;

/// <summary>Shared rules so every master list is validated the same way.</summary>
internal static class MasterRules
{
    // Smallest column sizes across master tables, so no valid input can overflow a column.
    public const int CodeMax = 30;
    public const int NameMax = 100;
    public const int CategoryMax = 50;

    public static void Code<T>(IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Code is required.")
            .MaximumLength(CodeMax).WithMessage($"Code must be {CodeMax} characters or fewer.")
            .Matches("^[A-Za-z0-9_]+$").WithMessage("Code can only contain letters, numbers and underscores (e.g. FULLY_FURNISHED).");

    public static void Name<T>(IRuleBuilderInitial<T, string> rule) =>
        rule.Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Name is required.")
            .Must(n => n.Trim().Length >= 2).WithMessage("Name must be at least 2 characters.")
            .MaximumLength(NameMax).WithMessage($"Name must be {NameMax} characters or fewer.");

    public static void DisplayOrder<T>(IRuleBuilderInitial<T, int> rule) =>
        rule.InclusiveBetween(0, 9999).WithMessage("Display order must be between 0 and 9999.");
}

public sealed class UpsertSimpleMasterRequestValidator : AbstractValidator<UpsertSimpleMasterRequest>
{
    public UpsertSimpleMasterRequestValidator()
    {
        MasterRules.Code(RuleFor(x => x.Code));
        MasterRules.Name(RuleFor(x => x.Name));
    }
}

public sealed class UpsertOrderedMasterRequestValidator : AbstractValidator<UpsertOrderedMasterRequest>
{
    public UpsertOrderedMasterRequestValidator()
    {
        MasterRules.Code(RuleFor(x => x.Code));
        MasterRules.Name(RuleFor(x => x.Name));
        MasterRules.DisplayOrder(RuleFor(x => x.DisplayOrder));
    }
}

public sealed class UpsertCategorizedMasterRequestValidator : AbstractValidator<UpsertCategorizedMasterRequest>
{
    public UpsertCategorizedMasterRequestValidator()
    {
        MasterRules.Code(RuleFor(x => x.Code));
        MasterRules.Name(RuleFor(x => x.Name));
        MasterRules.DisplayOrder(RuleFor(x => x.DisplayOrder));
        RuleFor(x => x.Category)
            .MaximumLength(MasterRules.CategoryMax)
            .WithMessage($"Category must be {MasterRules.CategoryMax} characters or fewer.");
    }
}

public sealed class UpsertCondominiumRequestValidator : AbstractValidator<UpsertCondominiumRequest>
{
    public UpsertCondominiumRequestValidator()
    {
        RuleFor(x => x.Name).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Condominium name is required.")
            .Must(n => n.Trim().Length >= 2).WithMessage("Condominium name must be at least 2 characters.")
            .MaximumLength(200).WithMessage("Condominium name must be 200 characters or fewer.");
        RuleFor(x => x.DeveloperName)
            .MaximumLength(200).WithMessage("Developer name must be 200 characters or fewer.");
        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Address must be 500 characters or fewer.");
        RuleFor(x => x.DistrictId)
            .GreaterThan((short)0).When(x => x.DistrictId.HasValue)
            .WithMessage("Please select a valid district.");
        RuleFor(x => x.TotalFloors)
            .InclusiveBetween(1, 200).When(x => x.TotalFloors.HasValue)
            .WithMessage("Total floors must be between 1 and 200.");
        // Sri Lanka bounding box (with margin) — catches swapped or mistyped coordinates.
        RuleFor(x => x.Latitude)
            .InclusiveBetween(5.5m, 10.2m).When(x => x.Latitude.HasValue)
            .WithMessage("Latitude must be within Sri Lanka (between 5.5 and 10.2).");
        RuleFor(x => x.Longitude)
            .InclusiveBetween(79.3m, 82.2m).When(x => x.Longitude.HasValue)
            .WithMessage("Longitude must be within Sri Lanka (between 79.3 and 82.2).");
        RuleFor(x => x)
            .Must(x => x.Latitude.HasValue == x.Longitude.HasValue)
            .WithMessage("Enter both latitude and longitude, or leave both empty.");
    }
}

public sealed class UpsertSystemConfigRequestValidator : AbstractValidator<UpsertSystemConfigRequest>
{
    public UpsertSystemConfigRequestValidator()
    {
        RuleFor(x => x.ConfigValue).Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Value is required.")
            .MaximumLength(1000).WithMessage("Value must be 1000 characters or fewer.");
        RuleFor(x => x.Description)
            .MaximumLength(200).WithMessage("Description must be 200 characters or fewer.");
    }
}
