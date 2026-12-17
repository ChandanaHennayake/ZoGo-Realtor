using System.Reflection;
using zogo.Application.DTOs.Admin;
using zogo.Application.DTOs.Authentication;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Services;
using zogo.Application.Validators.Admin;
using zogo.Application.Validators.Authentication;

namespace zogo.UnitTests.Application.Admin;

public class AdminMasterValidatorTests
{
    [Theory]
    [InlineData("", "Furnished", "Code is required.")]
    [InlineData("FULLY FURNISHED", "Furnished", "Code can only contain letters, numbers and underscores (e.g. FULLY_FURNISHED).")]
    [InlineData("THIS_CODE_IS_DEFINITELY_LONGER_THAN_30", "Furnished", "Code must be 30 characters or fewer.")]
    [InlineData("FURNISHED", "", "Name is required.")]
    [InlineData("FURNISHED", "F", "Name must be at least 2 characters.")]
    public void Simple_master_rejects_bad_input_with_readable_message(string code, string name, string expected)
    {
        var result = new UpsertSimpleMasterRequestValidator().Validate(new UpsertSimpleMasterRequest { Code = code, Name = name });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.ErrorMessage == expected);
    }

    [Fact]
    public void Simple_master_accepts_valid_input()
    {
        var result = new UpsertSimpleMasterRequestValidator().Validate(new UpsertSimpleMasterRequest { Code = "FULLY_FURNISHED", Name = "Fully furnished" });
        Assert.True(result.IsValid);
    }

    [Fact]
    public void Null_code_is_a_validation_error_not_a_crash()
    {
        var result = new UpsertSimpleMasterRequestValidator().Validate(new UpsertSimpleMasterRequest { Code = null!, Name = "House" });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Code is required.");
    }

    [Fact]
    public void Categorized_master_checks_order_and_category_length()
    {
        var result = new UpsertCategorizedMasterRequestValidator().Validate(new UpsertCategorizedMasterRequest
        {
            Code = "POOL", Name = "Pool", DisplayOrder = -1, Category = new string('x', 51)
        });

        Assert.Contains(result.Errors, e => e.ErrorMessage.StartsWith("Display order"));
        Assert.Contains(result.Errors, e => e.ErrorMessage.StartsWith("Category must be"));
    }

    [Fact]
    public void Condominium_requires_coordinates_inside_sri_lanka_and_in_pairs()
    {
        var validator = new UpsertCondominiumRequestValidator();

        var outside = validator.Validate(new UpsertCondominiumRequest { Name = "Altair", Latitude = 51.5m, Longitude = 79.9m });
        Assert.Contains(outside.Errors, e => e.ErrorMessage.StartsWith("Latitude must be within Sri Lanka"));

        var half = validator.Validate(new UpsertCondominiumRequest { Name = "Altair", Latitude = 6.9m });
        Assert.Contains(half.Errors, e => e.ErrorMessage == "Enter both latitude and longitude, or leave both empty.");

        var ok = validator.Validate(new UpsertCondominiumRequest { Name = "Altair", Latitude = 6.92m, Longitude = 79.85m, TotalFloors = 68, DistrictId = 1 });
        Assert.True(ok.IsValid);
    }

    [Fact]
    public void Condominium_floors_must_be_realistic()
    {
        var result = new UpsertCondominiumRequestValidator().Validate(new UpsertCondominiumRequest { Name = "Altair", TotalFloors = 0 });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Total floors must be between 1 and 200.");
    }

    [Fact]
    public void System_setting_requires_a_value()
    {
        var result = new UpsertSystemConfigRequestValidator().Validate(new UpsertSystemConfigRequest { ConfigValue = "" });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Value is required.");
    }

    [Theory]
    [InlineData("short1A", "New password must be at least 8 characters.")]
    [InlineData("alllowercase1", "New password must contain at least one uppercase letter.")]
    [InlineData("NoNumbersHere", "New password must contain at least one number.")]
    public void Change_password_enforces_strength(string newPassword, string expected)
    {
        var result = new ChangePasswordRequestValidator().Validate(new ChangePasswordRequest { CurrentPassword = "Admin@12345", NewPassword = newPassword });
        Assert.Contains(result.Errors, e => e.ErrorMessage == expected);
    }

    [Fact]
    public void Change_password_rejects_reusing_the_current_password()
    {
        var result = new ChangePasswordRequestValidator().Validate(new ChangePasswordRequest { CurrentPassword = "Admin@12345", NewPassword = "Admin@12345" });
        Assert.Contains(result.Errors, e => e.ErrorMessage == "Your new password must be different from your current password.");
    }
}

public class PropertyStatusProtectionTests
{
    private static (AdminMasterService Service, FakeRepository Repo) Create()
    {
        var proxy = DispatchProxy.Create<IAdminMasterRepository, FakeRepository>();
        var repo = (FakeRepository)(object)proxy;
        return (new AdminMasterService(proxy), repo);
    }

    [Fact]
    public async Task Core_status_cannot_be_deleted()
    {
        var (service, repo) = Create();
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => service.DeletePropertyStatusAsync(1));
        Assert.Contains("core workflow status", ex.Message);
        Assert.DoesNotContain("DeletePropertyStatusAsync", repo.Calls);
    }

    [Fact]
    public async Task Core_status_cannot_be_deactivated()
    {
        var (service, repo) = Create();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SetPropertyStatusActiveAsync(1, false));
        Assert.DoesNotContain("SetPropertyStatusActiveAsync", repo.Calls);
    }

    [Fact]
    public async Task Core_status_code_cannot_be_changed_but_can_be_renamed()
    {
        var (service, repo) = Create();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.UpdatePropertyStatusAsync(1, new UpsertSimpleMasterRequest { Code = "DRAFTS", Name = "Draft", IsActive = true }));

        await service.UpdatePropertyStatusAsync(1, new UpsertSimpleMasterRequest { Code = "draft", Name = "Draft listing", IsActive = true });
        Assert.Contains("UpdatePropertyStatusAsync", repo.Calls);
    }

    [Fact]
    public async Task Custom_status_can_be_deactivated_and_deleted()
    {
        var (service, repo) = Create();
        await service.SetPropertyStatusActiveAsync(2, false);
        await service.DeletePropertyStatusAsync(2);
        Assert.Contains("SetPropertyStatusActiveAsync", repo.Calls);
        Assert.Contains("DeletePropertyStatusAsync", repo.Calls);
    }

    public class FakeRepository : DispatchProxy
    {
        public List<string> Calls { get; } = new();

        private static readonly IReadOnlyList<SimpleMasterResponse> Statuses = new List<SimpleMasterResponse>
        {
            new() { Id = 1, Code = "DRAFT", Name = "Draft", IsActive = true },
            new() { Id = 2, Code = "ON_HOLD", Name = "On hold", IsActive = true }
        };

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            Calls.Add(method!.Name);
            return method.Name switch
            {
                "GetPropertyStatusesAsync" => Task.FromResult(Statuses),
                "UpdatePropertyStatusAsync" => Task.FromResult<SimpleMasterResponse?>(Statuses[0]),
                _ when method.ReturnType == typeof(Task<bool>) => Task.FromResult(true),
                _ => throw new NotSupportedException(method.Name)
            };
        }
    }
}
