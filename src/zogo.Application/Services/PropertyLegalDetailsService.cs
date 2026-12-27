using zogo.Application.DTOs.Property.LegalDetails;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Property;

namespace zogo.Application.Services;

public sealed class PropertyLegalDetailsService : IPropertyLegalDetailsService
{
    private readonly IPropertyRepository _propertyRepository;
    private readonly IPropertyLegalDetailsRepository _legalDetailsRepository;
    private readonly IPropertyReapprovalService _reapprovalService;
    private readonly IUnitOfWork _unitOfWork;

    public PropertyLegalDetailsService(
        IPropertyRepository propertyRepository,
        IPropertyLegalDetailsRepository legalDetailsRepository,
        IPropertyReapprovalService reapprovalService,
        IUnitOfWork unitOfWork)
    {
        _propertyRepository = propertyRepository;
        _legalDetailsRepository = legalDetailsRepository;
        _reapprovalService = reapprovalService;
        _unitOfWork = unitOfWork;
    }

    public async Task<GetPropertyLegalDetailsResponse> CreateAsync(
        Guid userId,
        Guid propertyId,
        CreatePropertyLegalDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            throw new KeyNotFoundException("Property not found.");

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not the owner of this property.");

        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var existing = await _legalDetailsRepository
            .GetByPropertyIdAsync(propertyId, cancellationToken);

        if (existing is not null)
        {
            var changed = GetChangedLegalFields(
                existing,
                request.OwnershipType,
                request.HasMortgage,
                request.MortgageProvider,
                request.HasLegalIssues,
                request.LegalIssueDescription,
                request.LegalVerified);

            existing.Update(
                request.OwnershipType,
                request.HasMortgage,
                request.MortgageProvider,
                request.HasLegalIssues,
                request.LegalIssueDescription,
                request.LegalVerified,
                request.VerifiedBy,
                request.VerifiedAt);
            if ((existing.OwnershipOtherText ?? "") != (request.OwnershipOtherText?.Trim() ?? "")) changed.Add("Ownership Type");
            existing.SetOwnershipOtherText(request.OwnershipOtherText);

            if (changed.Count > 0)
            {
                await _reapprovalService.HandlePublishedPropertyEditAsync(
                    property,
                    userId,
                    $"Legal Details ({string.Join(", ", changed)})",
                    cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToResponse(existing);
        }

        var legalDetails = PropertyLegalDetails.Create(
            propertyId,
            request.OwnershipType,
            request.HasMortgage,
            request.MortgageProvider,
            request.HasLegalIssues,
            request.LegalIssueDescription,
            request.LegalVerified,
            request.VerifiedBy,
            request.VerifiedAt);

        legalDetails.SetOwnershipOtherText(request.OwnershipOtherText);

        await _legalDetailsRepository.AddAsync(
            legalDetails,
            cancellationToken);

        await _reapprovalService.HandlePublishedPropertyEditAsync(property, userId, "Legal Details", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(legalDetails);
    }

    public async Task<GetPropertyLegalDetailsResponse?> GetByPropertyIdAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            return null;

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not the owner of this property.");

        var legalDetails = await _legalDetailsRepository
            .GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        return legalDetails is null
            ? null
            : MapToResponse(legalDetails);
    }

    public async Task<GetPropertyLegalDetailsResponse> UpdateAsync(
        Guid userId,
        Guid propertyId,
        UpdatePropertyLegalDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            throw new KeyNotFoundException("Property not found.");

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not the owner of this property.");

        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException("Sold or rented properties cannot be updated.");

        var legalDetails = await _legalDetailsRepository
            .GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        if (legalDetails is null)
            throw new KeyNotFoundException(
                "Legal details not found for this property.");

        var changed = GetChangedLegalFields(
            legalDetails,
            request.OwnershipType,
            request.HasMortgage,
            request.MortgageProvider,
            request.HasLegalIssues,
            request.LegalIssueDescription,
            request.LegalVerified);

        legalDetails.Update(
            request.OwnershipType,
            request.HasMortgage,
            request.MortgageProvider,
            request.HasLegalIssues,
            request.LegalIssueDescription,
            request.LegalVerified,
            request.VerifiedBy,
            request.VerifiedAt);
        if ((legalDetails.OwnershipOtherText ?? "") != (request.OwnershipOtherText?.Trim() ?? "")) changed.Add("Ownership Type");
        legalDetails.SetOwnershipOtherText(request.OwnershipOtherText);

        if (changed.Count > 0)
        {
            await _reapprovalService.HandlePublishedPropertyEditAsync(
                property,
                userId,
                $"Legal Details ({string.Join(", ", changed)})",
                cancellationToken);
        }
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(legalDetails);
    }

    private static List<string> GetChangedLegalFields(
        PropertyLegalDetails existing,
        short? ownershipType,
        bool hasMortgage,
        string? mortgageProvider,
        bool hasLegalIssues,
        string? legalIssueDescription,
        bool legalVerified)
    {
        var changed = new List<string>();
        if (existing.OwnershipType != ownershipType)
            changed.Add("Ownership Type");
        var normMort = string.IsNullOrWhiteSpace(mortgageProvider) ? null : mortgageProvider.Trim();
        var existMort = string.IsNullOrWhiteSpace(existing.MortgageProvider) ? null : existing.MortgageProvider.Trim();
        if (existing.HasMortgage != hasMortgage || !string.Equals(existMort, normMort, StringComparison.Ordinal))
            changed.Add("Mortgage");
        var normIss = string.IsNullOrWhiteSpace(legalIssueDescription) ? null : legalIssueDescription.Trim();
        var existIss = string.IsNullOrWhiteSpace(existing.LegalIssueDescription) ? null : existing.LegalIssueDescription.Trim();
        if (existing.HasLegalIssues != hasLegalIssues || !string.Equals(existIss, normIss, StringComparison.Ordinal))
            changed.Add("Legal Disputes");
        if (existing.LegalVerified != legalVerified)
            changed.Add("Legal Verification");
        return changed;
    }

    private static GetPropertyLegalDetailsResponse MapToResponse(
        PropertyLegalDetails legalDetails)
    {
        return new GetPropertyLegalDetailsResponse
        {
            PropertyId = legalDetails.PropertyId,
            OwnershipType = legalDetails.OwnershipType,
            HasMortgage = legalDetails.HasMortgage,
            MortgageProvider = legalDetails.MortgageProvider,
            HasLegalIssues = legalDetails.HasLegalIssues,
            LegalIssueDescription = legalDetails.LegalIssueDescription,
            LegalVerified = legalDetails.LegalVerified,
            VerifiedBy = legalDetails.VerifiedBy,
            VerifiedAt = legalDetails.VerifiedAt,
            OwnershipOtherText = legalDetails.OwnershipOtherText
        };
    }
}