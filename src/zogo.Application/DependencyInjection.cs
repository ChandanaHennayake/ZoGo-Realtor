using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using zogo.Application.DTOs.Admin;
using zogo.Application.DTOs.Authentication;
using zogo.Application.Validators.Admin;
using zogo.Application.Validators.Authentication;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Application.Services;
using zogo.Application.Services.Authentication;

namespace zogo.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<IAgentApplicationService, AgentApplicationService>();
        services.AddScoped<IAgentLoyaltyService, AgentLoyaltyService>();
        services.AddScoped<IAgentReviewService, AgentReviewService>();
        services.AddScoped<IPropertyLifecycleService, PropertyLifecycleService>();

        services.AddScoped<IPropertyService, PropertyService>();
        services.AddScoped<IPropertyReapprovalService, PropertyReapprovalService>();

        services.AddScoped<ISellerService, SellerService>();

        services.AddScoped<IApartmentDetailsService, ApartmentDetailsService>();

        services.AddScoped<IPropertyLegalDetailsService, PropertyLegalDetailsService>();
        services.AddScoped<IPropertyFinancialsService, PropertyFinancialsService>();

        services.AddScoped<IPropertyFeatureService, PropertyFeatureService>();

        services.AddScoped<IPropertyAmenityService, PropertyAmenityService>();

        services.AddScoped<IPropertyMediaService, PropertyMediaService>();
        services.AddScoped<IPropertyDocumentService, PropertyDocumentService>();

        services.AddScoped<ICommonService, CommonService>();

        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<IPropertyInterestService, PropertyInterestService>();
        services.AddScoped<IBuyerPropertyInteractionService, BuyerPropertyInteractionService>();
        services.AddScoped<IBuyerPropertyService, BuyerPropertyService>();

        services.AddScoped<IAdminAgentService, AdminAgentService>();
        services.AddScoped<IAdminPropertyService, AdminPropertyService>();
        services.AddScoped<IAdminConfigurationService, AdminConfigurationService>();
        services.AddScoped<IAdminMasterService, AdminMasterService>();
        services.AddScoped<IAgentService, AgentService>();
        services.AddScoped<IAgentNotificationService, AgentNotificationService>();
        services.AddScoped<IPropertyVisitService, PropertyVisitService>();
        services.AddScoped<IPropertyOfferService, PropertyOfferService>();
        services.AddScoped<IPropertyTransactionService, PropertyTransactionService>();
        services.AddScoped<IUserNotificationService, UserNotificationService>();

        // Request validators (run automatically by the API ValidationFilter)
        services.AddSingleton<IValidator<UpsertSimpleMasterRequest>, UpsertSimpleMasterRequestValidator>();
        services.AddSingleton<IValidator<UpsertOrderedMasterRequest>, UpsertOrderedMasterRequestValidator>();
        services.AddSingleton<IValidator<UpsertCategorizedMasterRequest>, UpsertCategorizedMasterRequestValidator>();
        services.AddSingleton<IValidator<UpsertCondominiumRequest>, UpsertCondominiumRequestValidator>();
        services.AddSingleton<IValidator<UpsertSystemConfigRequest>, UpsertSystemConfigRequestValidator>();
        services.AddSingleton<IValidator<ChangePasswordRequest>, ChangePasswordRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentApplications.SubmitAgentApplicationRequest>, zogo.Application.Validators.AgentApplications.SubmitAgentApplicationRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentApplications.ApproveAgentApplicationRequest>, zogo.Application.Validators.AgentApplications.ApproveAgentApplicationRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentApplications.RejectAgentApplicationRequest>, zogo.Application.Validators.AgentApplications.RejectAgentApplicationRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentLoyalty.SubmitAgentReviewRequest>, zogo.Application.Validators.AgentLoyalty.SubmitAgentReviewRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentLoyalty.UpdateAgentTierRequest>, zogo.Application.Validators.AgentLoyalty.UpdateAgentTierRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentLoyalty.AdjustAgentPointsRequest>, zogo.Application.Validators.AgentLoyalty.AdjustAgentPointsRequestValidator>();
        services.AddSingleton<IValidator<zogo.Application.DTOs.AgentLoyalty.AgentPointsRules>, zogo.Application.Validators.AgentLoyalty.AgentPointsRulesValidator>();

        return services;
    }
}
