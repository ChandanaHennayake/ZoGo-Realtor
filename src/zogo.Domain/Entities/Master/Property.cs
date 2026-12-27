namespace zogo.Domain.Entities.Master;

public class Property
{
    private Property()
    {
    }

    public Guid Id { get; private set; }

    public string ReferenceNo { get; private set; } = null!;

    public Guid OwnerUserId { get; private set; }

    public short PropertyTypeId { get; private set; }

    public short ListingTypeId { get; private set; }

    public string Title { get; private set; } = null!;

    public string? Description { get; private set; }

    public short ProvinceId { get; private set; }

    public short DistrictId { get; private set; }

    public int? DivisionalSecretariatId { get; private set; }

    public int? GnDivisionId { get; private set; }

    public int CityId { get; private set; }

    public string AddressLine1 { get; private set; } = null!;

    public string? AddressLine2 { get; private set; }

    public string? PostalCode { get; private set; }

    public decimal? Latitude { get; private set; }

    public decimal? Longitude { get; private set; }

    public decimal AskingPrice { get; private set; }

    public bool IsNegotiable { get; private set; }

    public short Status { get; private set; }

    public int ViewCount { get; private set; }

    public DateTime? PublishedAt { get; private set; }

    public DateTime? SoldAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public Guid? UpdatedBy { get; private set; }

    public DateTime? UpdatedAt { get; private set; }

    public DateTime? DeletedAt { get; private set; }

    /// <summary>Who marked the property sold (agent, or the flow that closed the deal).</summary>
    public Guid? SoldByUserId { get; private set; }

    /// <summary>Who removed (soft-deleted) the property.</summary>
    public Guid? DeletedByUserId { get; private set; }

    /// <summary>Removed by its seller. Same as the database's computed "IsDeleted" column.</summary>
    public bool IsDeleted => DeletedAt.HasValue;


    public static Property CreateDraft(
        string referenceNo,
        Guid ownerUserId,
        short propertyTypeId,
        short listingTypeId,
        string title,
        string? description,
        short provinceId,
        short districtId,
        int? divisionalSecretariatId,
        int? gnDivisionId,
        int cityId,
        string addressLine1,
        string? addressLine2,
        string? postalCode,
        decimal? latitude,
        decimal? longitude,
        decimal askingPrice,
        bool isNegotiable,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(referenceNo))
            throw new ArgumentException(
                "Reference number is required.",
                nameof(referenceNo));

        if (ownerUserId == Guid.Empty)
            throw new ArgumentException(
                "Owner user ID is required.",
                nameof(ownerUserId));

        if (propertyTypeId <= 0)
            throw new ArgumentException(
                "Property type is required.",
                nameof(propertyTypeId));

        if (listingTypeId <= 0)
            throw new ArgumentException(
                "Listing type is required.",
                nameof(listingTypeId));

        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException(
                "Property title is required.",
                nameof(title));

        if (provinceId <= 0)
            throw new ArgumentException(
                "Province is required.",
                nameof(provinceId));

        if (districtId <= 0)
            throw new ArgumentException(
                "District is required.",
                nameof(districtId));

        if (cityId <= 0)
            throw new ArgumentException(
                "City is required.",
                nameof(cityId));

        if (string.IsNullOrWhiteSpace(addressLine1))
            throw new ArgumentException(
                "Address line 1 is required.",
                nameof(addressLine1));

        if (askingPrice < 0)
            throw new ArgumentException(
                "Asking price cannot be negative.",
                nameof(askingPrice));

        if (createdBy == Guid.Empty)
            throw new ArgumentException(
                "Created by user ID is required.",
                nameof(createdBy));

        return new Property
        {
            Id = Guid.NewGuid(),

            ReferenceNo = referenceNo.Trim(),

            OwnerUserId = ownerUserId,

            PropertyTypeId = propertyTypeId,
            ListingTypeId = listingTypeId,

            Title = title.Trim(),

            Description = string.IsNullOrWhiteSpace(description)
                ? null
                : description.Trim(),

            ProvinceId = provinceId,
            DistrictId = districtId,
            DivisionalSecretariatId = divisionalSecretariatId,
            GnDivisionId = gnDivisionId,
            CityId = cityId,

            AddressLine1 = addressLine1.Trim(),

            AddressLine2 = string.IsNullOrWhiteSpace(addressLine2)
                ? null
                : addressLine2.Trim(),

            PostalCode = string.IsNullOrWhiteSpace(postalCode)
                ? null
                : postalCode.Trim(),

            Latitude = latitude,
            Longitude = longitude,

            AskingPrice = askingPrice,
            IsNegotiable = isNegotiable,

            // Property status:
            // 1 = DRAFT
            Status = 1,

            PublishedAt = null,
            SoldAt = null,

            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow,

            UpdatedBy = null,
            UpdatedAt = null,
            DeletedAt = null
        };
    }


    public void Update(
        string title,
        string? description,
        short propertyTypeId,
        short listingTypeId,
        short provinceId,
        short districtId,
        int? divisionalSecretariatId,
        int? gnDivisionId,
        int cityId,
        string addressLine1,
        string? addressLine2,
        string? postalCode,
        decimal? latitude,
        decimal? longitude,
        decimal askingPrice,
        bool isNegotiable,
        Guid updatedBy)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException(
                "Property title is required.",
                nameof(title));

        if (provinceId <= 0)
            throw new ArgumentException(
                "Province is required.",
                nameof(provinceId));

        if (districtId <= 0)
            throw new ArgumentException(
                "District is required.",
                nameof(districtId));

        if (cityId <= 0)
            throw new ArgumentException(
                "City is required.",
                nameof(cityId));

        if (string.IsNullOrWhiteSpace(addressLine1))
            throw new ArgumentException(
                "Address line 1 is required.",
                nameof(addressLine1));

        if (askingPrice < 0)
            throw new ArgumentException(
                "Asking price cannot be negative.",
                nameof(askingPrice));

        Title = title.Trim();

        Description = string.IsNullOrWhiteSpace(description)
            ? null
            : description.Trim();

        PropertyTypeId = propertyTypeId;
        ListingTypeId = listingTypeId;

        ProvinceId = provinceId;
        DistrictId = districtId;
        DivisionalSecretariatId = divisionalSecretariatId;
        GnDivisionId = gnDivisionId;
        CityId = cityId;

        AddressLine1 = addressLine1.Trim();

        AddressLine2 = string.IsNullOrWhiteSpace(addressLine2)
            ? null
            : addressLine2.Trim();

        PostalCode = string.IsNullOrWhiteSpace(postalCode)
            ? null
            : postalCode.Trim();

        Latitude = latitude;
        Longitude = longitude;

        AskingPrice = askingPrice;
        IsNegotiable = isNegotiable;

        UpdatedBy = updatedBy;
        UpdatedAt = DateTime.UtcNow;
    }


    /// <summary>The free-text description, filled in at the end of the listing form.</summary>
    public void SetDescription(string? description, Guid updatedBy)
    {
        var d = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (d is { Length: > 4000 })
            throw new ArgumentException("Please keep the description under 4000 characters.", nameof(description));
        Description = d;
        UpdatedBy = updatedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    public void ChangeStatus(
        short status,
        Guid changedBy)
    {
        if (status <= 0)
            throw new ArgumentException(
                "Property status is required.",
                nameof(status));

        Status = status;

        if (status == 2)
        {
            PublishedAt = DateTime.UtcNow;
        }

        UpdatedBy = changedBy;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkSold(Guid changedBy)
    {
        Status = 5; // SOLD
        SoldAt = DateTime.UtcNow;
        SoldByUserId = changedBy;
        UpdatedBy = changedBy;
        UpdatedAt = DateTime.UtcNow;
    }


    public void SoftDelete(Guid deletedBy)
    {
        DeletedAt = DateTime.UtcNow;
        DeletedByUserId = deletedBy;
        UpdatedBy = deletedBy;
        UpdatedAt = DateTime.UtcNow;
    }
}
