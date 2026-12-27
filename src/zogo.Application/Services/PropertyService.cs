using zogo.Application.DTOs.Properties;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Master;

namespace zogo.Application.Services;

public sealed class PropertyService : IPropertyService
{
    private const short DraftStatus = 1;

    private readonly IPropertyRepository _propertyRepository;
    private readonly IPropertyDocumentRepository _propertyDocumentRepository;
    private readonly ICommonRepository _commonRepository;
    private readonly IUserNotificationRepository _notificationRepository;
    private readonly ISystemConfigurationRepository _systemConfigurationRepository;
    private readonly IPropertyReapprovalService _reapprovalService;
    private readonly IUnitOfWork _unitOfWork;

    public PropertyService(
        IPropertyRepository propertyRepository,
        IPropertyDocumentRepository propertyDocumentRepository,
        ICommonRepository commonRepository,
        IUserNotificationRepository notificationRepository,
        ISystemConfigurationRepository systemConfigurationRepository,
        IPropertyReapprovalService reapprovalService,
        IUnitOfWork unitOfWork)
    {
        _propertyRepository = propertyRepository;
        _propertyDocumentRepository = propertyDocumentRepository;
        _commonRepository = commonRepository;
        _notificationRepository = notificationRepository;
        _systemConfigurationRepository = systemConfigurationRepository;
        _reapprovalService = reapprovalService;
        _unitOfWork = unitOfWork;
    }

    public async Task<CreatePropertyResponse> CreateDraftAsync(
        Guid userId,
        CreatePropertyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));
        }

        // =========================================================
        // Validation
        // =========================================================

        // Always generate official reference number from DB sequence on save (+1 ID in DB)
        request.ReferenceNo = await _systemConfigurationRepository.GenerateAndIncrementPropertyReferenceNoAsync(request.PropertyTypeId, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException(
                "Property title is required.",
                nameof(request.Title));
        }

        if (request.PropertyTypeId <= 0)
        {
            throw new ArgumentException(
                "Property type is required.",
                nameof(request.PropertyTypeId));
        }

        if (request.ListingTypeId <= 0)
        {
            throw new ArgumentException(
                "Listing type is required.",
                nameof(request.ListingTypeId));
        }

        if (request.ProvinceId <= 0)
        {
            throw new ArgumentException(
                "Province is required.",
                nameof(request.ProvinceId));
        }

        if (request.DistrictId <= 0)
        {
            throw new ArgumentException(
                "District is required.",
                nameof(request.DistrictId));
        }

        if (request.CityId <= 0)
        {
            throw new ArgumentException(
                "City is required.",
                nameof(request.CityId));
        }

        if (string.IsNullOrWhiteSpace(request.AddressLine1))
        {
            throw new ArgumentException(
                "Address line 1 is required.",
                nameof(request.AddressLine1));
        }

        if (request.AskingPrice < 0)
        {
            throw new ArgumentException(
                "Asking price cannot be negative.",
                nameof(request.AskingPrice));
        }

        // =========================================================
        // Create property
        // =========================================================

        var property = Property.CreateDraft(
            request.ReferenceNo,
            userId,
            request.PropertyTypeId,
            request.ListingTypeId,
            request.Title,
            request.Description,
            request.ProvinceId,
            request.DistrictId,
            request.DivisionalSecretariatId,
            request.GnDivisionId,
            request.CityId,
            request.AddressLine1,
            request.AddressLine2,
            request.PostalCode,
            request.Latitude,
            request.Longitude,
            request.AskingPrice,
            request.IsNegotiable,
            userId);

        // =========================================================
        // Save
        // =========================================================

        await _propertyRepository.AddAsync(
            property,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // =========================================================
        // Response
        // =========================================================

        return new CreatePropertyResponse
        {
            PropertyId = property.Id,
            ReferenceNo = property.ReferenceNo,
            OwnerUserId = property.OwnerUserId,
            Status = property.Status,
            StatusName = ResolveStatusName(property.Status),
            CreatedAt = property.CreatedAt
        };
    }

    public async Task<GetPropertyResponse?> GetByIdAsync(
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null)
            return null;

        string? adminNotes = null;
        string? rejectionReason = null;
        if (property.Status == 9 || property.Status == 10)
        {
            var note = await _notificationRepository.GetLatestByReferenceAsync(
                property.Id.ToString(),
                property.Status == 9 ? "CHANGES_REQUESTED" : "PROPERTY_REJECTED",
                cancellationToken);
            if (note != null)
            {
                if (property.Status == 9)
                    adminNotes = note.Message;
                else
                    rejectionReason = note.Message;
            }
        }

        string? updatedParts = null;
        if (property.Status == 3 || property.Status == 4 || property.Status == 9)
        {
            var reapprovalDict = await _notificationRepository.GetLatestReapprovalNotesForReferencesAsync(
                [property.Id.ToString()],
                cancellationToken);
            reapprovalDict.TryGetValue(property.Id.ToString(), out updatedParts);
        }

        var lookups = await _propertyRepository.GetLookupNamesAsync([property], cancellationToken);
        var filledSummaries = await _propertyRepository.GetFilledSummariesByPropertyIdsAsync([property.Id], cancellationToken);
        filledSummaries.TryGetValue(property.Id, out var summary);

        var mediaCount = summary?.MediaCount ?? 0;
        var featureCount = summary?.FeatureCount ?? 0;
        var amenityCount = summary?.AmenityCount ?? 0;
        var documentCount = summary?.DocumentCount ?? 0;
        var hasFinancials = summary?.HasFinancials ?? false;
        var hasLegalDetails = summary?.HasLegalDetails ?? false;
        var hasApartmentDetails = summary?.HasApartmentDetails ?? false;
        var filledCount = 1
            + (featureCount > 0 || hasApartmentDetails ? 1 : 0)
            + (amenityCount > 0 ? 1 : 0)
            + (hasFinancials ? 1 : 0)
            + (hasLegalDetails ? 1 : 0)
            + (documentCount > 0 ? 1 : 0)
            + (mediaCount > 0 ? 1 : 0);

        return new GetPropertyResponse
        {
            PropertyId = property.Id,
            ReferenceNo = property.ReferenceNo,

            OwnerUserId = property.OwnerUserId,

            PropertyTypeId = property.PropertyTypeId,
            PropertyTypeName = lookups.PropertyTypes.GetValueOrDefault(property.PropertyTypeId),
            ListingTypeId = property.ListingTypeId,
            ListingTypeName = lookups.ListingTypes.GetValueOrDefault(property.ListingTypeId),

            Title = property.Title,
            Description = property.Description,

            ProvinceId = property.ProvinceId,
            Province = lookups.Provinces.GetValueOrDefault(property.ProvinceId),
            DistrictId = property.DistrictId,
            District = lookups.Districts.GetValueOrDefault(property.DistrictId),
            DivisionalSecretariatId = property.DivisionalSecretariatId,
            DivisionalSecretariatName = property.DivisionalSecretariatId.HasValue
                ? lookups.DivisionalSecretariats.GetValueOrDefault(property.DivisionalSecretariatId.Value)
                : null,
            GnDivisionId = property.GnDivisionId,
            GramaNiladhariName = property.GnDivisionId.HasValue
                ? lookups.GramaNiladhariDivisions.GetValueOrDefault(property.GnDivisionId.Value)
                : null,
            CityId = property.CityId,
            City = lookups.Cities.GetValueOrDefault(property.CityId),

            AddressLine1 = property.AddressLine1,
            AddressLine2 = property.AddressLine2,
            PostalCode = property.PostalCode,

            Latitude = property.Latitude,
            Longitude = property.Longitude,

            AskingPrice = property.AskingPrice,
            IsNegotiable = property.IsNegotiable,

            Status = property.Status,
            StatusName = ResolveStatusName(property.Status),
            ViewCount = property.ViewCount,

            MediaCount = mediaCount,
            FeatureCount = featureCount,
            AmenityCount = amenityCount,
            DocumentCount = documentCount,
            HasFinancials = hasFinancials,
            HasLegalDetails = hasLegalDetails,
            HasApartmentDetails = hasApartmentDetails,
            FilledSectionsCount = filledCount,
            TotalSectionsCount = 7,

            PublishedAt = property.PublishedAt,
            SoldAt = property.SoldAt,

            CreatedBy = property.CreatedBy,
            CreatedAt = property.CreatedAt,

            UpdatedBy = property.UpdatedBy,
            UpdatedAt = property.UpdatedAt,

            AdminNotes = adminNotes,
            RejectionReason = rejectionReason,
            UpdatedParts = updatedParts,
            DocumentRequests = await _propertyRepository.GetDocumentRequestsByPropertyIdAsync(property.Id, cancellationToken),
            FinalOffers = await _propertyRepository.GetFinalOffersByPropertyIdAsync(property.Id, cancellationToken)
        };
    }

    public async Task<IReadOnlyList<GetPropertyResponse>> GetMyPropertiesAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        var properties = await _propertyRepository.GetByOwnerUserIdAsync(
            userId,
            cancellationToken);

        var propertyIds = properties.Select(p => p.Id.ToString()).ToList();
        var notesDict = await _notificationRepository.GetLatestNotesForReferencesAsync(propertyIds, cancellationToken);
        var reapprovalDict = await _notificationRepository.GetLatestReapprovalNotesForReferencesAsync(propertyIds, cancellationToken);
        var docRequestsDict = await _propertyRepository.GetDocumentRequestsByOwnerUserIdAsync(userId, cancellationToken);
        var finalOffersDict = await _propertyRepository.GetFinalOffersByOwnerUserIdAsync(userId, cancellationToken);
        var filledSummaries = await _propertyRepository.GetFilledSummariesByOwnerUserIdAsync(userId, cancellationToken);
        var lookups = await _propertyRepository.GetLookupNamesAsync(properties, cancellationToken);

        return properties
            .Select(property =>
            {
                filledSummaries.TryGetValue(property.Id, out var summary);
                var mediaCount = summary?.MediaCount ?? 0;
                var featureCount = summary?.FeatureCount ?? 0;
                var amenityCount = summary?.AmenityCount ?? 0;
                var documentCount = summary?.DocumentCount ?? 0;
                var hasFinancials = summary?.HasFinancials ?? false;
                var hasLegalDetails = summary?.HasLegalDetails ?? false;
                var hasApartmentDetails = summary?.HasApartmentDetails ?? false;

                var filledCount = 1 // Basic details are always filled on creation
                    + (featureCount > 0 || hasApartmentDetails ? 1 : 0)
                    + (amenityCount > 0 ? 1 : 0)
                    + (hasFinancials ? 1 : 0)
                    + (hasLegalDetails ? 1 : 0)
                    + (documentCount > 0 ? 1 : 0)
                    + (mediaCount > 0 ? 1 : 0);

                return new GetPropertyResponse
                {
                    PropertyId = property.Id,
                    ReferenceNo = property.ReferenceNo,
                    OwnerUserId = property.OwnerUserId,

                    PropertyTypeId = property.PropertyTypeId,
                    PropertyTypeName = lookups.PropertyTypes.GetValueOrDefault(property.PropertyTypeId),
                    ListingTypeId = property.ListingTypeId,
                    ListingTypeName = lookups.ListingTypes.GetValueOrDefault(property.ListingTypeId),

                    Title = property.Title,
                    Description = property.Description,

                    ProvinceId = property.ProvinceId,
                    Province = lookups.Provinces.GetValueOrDefault(property.ProvinceId),
                    DistrictId = property.DistrictId,
                    District = lookups.Districts.GetValueOrDefault(property.DistrictId),
                    DivisionalSecretariatId = property.DivisionalSecretariatId,
                    DivisionalSecretariatName = property.DivisionalSecretariatId.HasValue
                        ? lookups.DivisionalSecretariats.GetValueOrDefault(property.DivisionalSecretariatId.Value)
                        : null,
                    GnDivisionId = property.GnDivisionId,
                    GramaNiladhariName = property.GnDivisionId.HasValue
                        ? lookups.GramaNiladhariDivisions.GetValueOrDefault(property.GnDivisionId.Value)
                        : null,
                    CityId = property.CityId,
                    City = lookups.Cities.GetValueOrDefault(property.CityId),

                    AddressLine1 = property.AddressLine1,
                    AddressLine2 = property.AddressLine2,
                    PostalCode = property.PostalCode,

                    Latitude = property.Latitude,
                    Longitude = property.Longitude,

                    AskingPrice = property.AskingPrice,
                    IsNegotiable = property.IsNegotiable,

                    Status = property.Status,
                    StatusName = ResolveStatusName(property.Status),
                    ViewCount = property.ViewCount,

                    MediaCount = mediaCount,
                    FeatureCount = featureCount,
                    AmenityCount = amenityCount,
                    DocumentCount = documentCount,
                    HasFinancials = hasFinancials,
                    HasLegalDetails = hasLegalDetails,
                    HasApartmentDetails = hasApartmentDetails,
                    FilledSectionsCount = filledCount,
                    TotalSectionsCount = 7,

                    PublishedAt = property.PublishedAt,
                    SoldAt = property.SoldAt,

                    CreatedBy = property.CreatedBy,
                    CreatedAt = property.CreatedAt,

                    UpdatedBy = property.UpdatedBy,
                    UpdatedAt = property.UpdatedAt,

                    AdminNotes = property.Status == 9 && notesDict.TryGetValue(property.Id.ToString(), out var note) ? note : null,
                    RejectionReason = property.Status == 10 && notesDict.TryGetValue(property.Id.ToString(), out var rej) ? rej : null,
                    UpdatedParts = (property.Status == 3 || property.Status == 4 || property.Status == 9) &&
                                   reapprovalDict.TryGetValue(property.Id.ToString(), out var upd)
                        ? upd
                        : null,
                    DocumentRequests = docRequestsDict.TryGetValue(property.Id, out var docReqs) ? docReqs : [],
                    FinalOffers = finalOffersDict.TryGetValue(property.Id, out var finalOffers) ? finalOffers : []
                };
            })
            .OrderByDescending(r => r.FilledSectionsCount)
            .ThenByDescending(r => r.UpdatedAt ?? r.CreatedAt)
            .ToList();
    }

    public async Task<bool> PublishAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            return false;

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not authorized to publish this property.");

        property.ChangeStatus(2, userId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> SubmitAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            return false;

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not authorized to submit this property.");

        // Allow submission from Draft (1), Changes Requested (9), Rejected (10), or already Pending/Under Review (4, 3)
        if (property.Status != 1 && property.Status != 9 && property.Status != 4 && property.Status != 3 && property.Status != 10)
            throw new InvalidOperationException(
                "This property cannot be submitted for review in its current status.");

        // Every section of the listing form must be filled in (documents are no longer part of it).
        var summaries = await _propertyRepository.GetFilledSummariesByPropertyIdsAsync([propertyId], cancellationToken);
        summaries.TryGetValue(propertyId, out var filled);
        var missing = new List<string>();
        if (filled is null || !filled.HasApartmentDetails) missing.Add("Details");
        if (string.IsNullOrWhiteSpace(property.Description)) missing.Add("Facilities (description)");
        if (filled is null || !filled.HasFinancials) missing.Add("Money");
        if (filled is null || !filled.HasLegalDetails) missing.Add("Legal");
        if ((filled?.MediaCount ?? 0) == 0) missing.Add("Photos");
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Please complete these sections before submitting: {string.Join(", ", missing)}.");

        // Status 4 = PENDING_APPROVAL
        property.ChangeStatus(4, userId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> UpdateAsync(
        Guid userId,
        Guid propertyId,
        UpdatePropertyRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (userId == Guid.Empty)
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));

        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        if (request.PropertyTypeId <= 0)
            throw new ArgumentException(
                "Property type is required.",
                nameof(request.PropertyTypeId));

        if (request.ListingTypeId <= 0)
            throw new ArgumentException(
                "Listing type is required.",
                nameof(request.ListingTypeId));

        if (string.IsNullOrWhiteSpace(request.Title))
            throw new ArgumentException(
                "Property title is required.",
                nameof(request.Title));

        if (request.ProvinceId <= 0)
            throw new ArgumentException(
                "Province is required.",
                nameof(request.ProvinceId));

        if (request.DistrictId <= 0)
            throw new ArgumentException(
                "District is required.",
                nameof(request.DistrictId));

        if (request.CityId <= 0)
            throw new ArgumentException(
                "City is required.",
                nameof(request.CityId));

        if (string.IsNullOrWhiteSpace(request.AddressLine1))
            throw new ArgumentException(
                "Address line 1 is required.",
                nameof(request.AddressLine1));

        if (request.AskingPrice < 0)
            throw new ArgumentException(
                "Asking price cannot be negative.",
                nameof(request.AskingPrice));

        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null)
            return false;

        if (property.OwnerUserId != userId)
            return false;

        if (property.Status == 5 || property.Status == 6)
            throw new InvalidOperationException(
                "Sold or rented properties cannot be updated.");

        var normalizedTitle = request.Title.Trim();
        var normalizedDesc = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        var normalizedAddr1 = request.AddressLine1.Trim();
        var normalizedAddr2 = string.IsNullOrWhiteSpace(request.AddressLine2) ? null : request.AddressLine2.Trim();
        var normalizedPostal = string.IsNullOrWhiteSpace(request.PostalCode) ? null : request.PostalCode.Trim();

        var changedParts = new List<string>();
        if (!string.Equals(property.Title, normalizedTitle, StringComparison.Ordinal))
            changedParts.Add("Title");
        if (!string.Equals(property.Description, normalizedDesc, StringComparison.Ordinal))
            changedParts.Add("Description");
        // The type decides which form the listing has, so it is fixed once the listing exists.
        if (property.PropertyTypeId != request.PropertyTypeId || property.ListingTypeId != request.ListingTypeId)
            throw new InvalidOperationException(
                "The property type and listing type can't be changed after the listing is created.");
        if (property.AskingPrice != request.AskingPrice || property.IsNegotiable != request.IsNegotiable)
            changedParts.Add("Price / Terms");
        if (property.ProvinceId != request.ProvinceId ||
            property.DistrictId != request.DistrictId ||
            property.DivisionalSecretariatId != request.DivisionalSecretariatId ||
            property.GnDivisionId != request.GnDivisionId ||
            property.CityId != request.CityId ||
            !string.Equals(property.AddressLine1, normalizedAddr1, StringComparison.Ordinal) ||
            !string.Equals(property.AddressLine2, normalizedAddr2, StringComparison.Ordinal) ||
            !string.Equals(property.PostalCode, normalizedPostal, StringComparison.Ordinal) ||
            property.Latitude != request.Latitude ||
            property.Longitude != request.Longitude)
            changedParts.Add("Location");

        property.Update(
            request.Title,
            request.Description,
            request.PropertyTypeId,
            request.ListingTypeId,
            request.ProvinceId,
            request.DistrictId,
            request.DivisionalSecretariatId,
            request.GnDivisionId,
            request.CityId,
            request.AddressLine1,
            request.AddressLine2,
            request.PostalCode,
            request.Latitude,
            request.Longitude,
            request.AskingPrice,
            request.IsNegotiable,
            userId);

        if (changedParts.Count > 0)
        {
            var basicSummary = $"Basic Details ({string.Join(", ", changedParts)})";
            await _reapprovalService.HandlePublishedPropertyEditAsync(property, userId, basicSummary, cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(
        Guid userId,
        Guid propertyId,
        CancellationToken cancellationToken = default)
    {
        var property = await _propertyRepository.GetByIdAsync(
            propertyId,
            cancellationToken);

        if (property is null || property.DeletedAt.HasValue)
            return false;

        if (property.OwnerUserId != userId)
            throw new UnauthorizedAccessException(
                "You are not authorized to remove this property.");

        property.SoftDelete(userId);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<string> GetNextReferenceNoAsync(short? propertyTypeId = null, CancellationToken cancellationToken = default)
    {
        return await _systemConfigurationRepository.PeekNextPropertyReferenceNoAsync(propertyTypeId, cancellationToken);
    }

    private static string ResolveStatusName(short status) => status switch
    {
        1 => "Draft",
        2 => "Published",
        3 => "Under Review",
        4 => "Pending Approval",
        5 => "Sold",
        6 => "Rented",
        7 => "Suspended",
        8 => "Inactive",
        9 => "Changes Requested",
        10 => "Rejected",
        _ => $"Status #{status}"
    };
}
