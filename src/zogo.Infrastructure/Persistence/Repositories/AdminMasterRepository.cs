using Microsoft.EntityFrameworkCore;
using zogo.Application.DTOs.Admin;
using zogo.Application.Interfaces.Repositories;
using zogo.Domain.Entities.Master;

namespace zogo.Infrastructure.Persistence.Repositories;

public sealed class AdminMasterRepository : IAdminMasterRepository
{
    private readonly ApplicationDbContext _context;

    public AdminMasterRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // ------------------------------------------------------------
    // Property Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.PropertyTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreatePropertyTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.PropertyTypes.AnyAsync(x => x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Property type code '{code}' already exists.");

        var entity = PropertyType.Create(code, request.Name, request.IsActive);
        await _context.PropertyTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdatePropertyTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PropertyTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.PropertyTypes.AnyAsync(x => x.Id != id && x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Property type code '{code}' already exists.");

        entity.Update(code, request.Name, request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetPropertyTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PropertyTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeletePropertyTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PropertyTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.Properties.AnyAsync(p => p.PropertyTypeId == id && p.DeletedAt == null, cancellationToken))
            throw new InvalidOperationException("Cannot delete property type because it is in use. Deactivate it instead.");
        _context.PropertyTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Listing Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetListingTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.ListingTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreateListingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.ListingTypes.AnyAsync(x => x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Listing type code '{code}' already exists.");

        var entity = ListingType.Create(code, request.Name, request.IsActive);
        await _context.ListingTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdateListingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ListingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.ListingTypes.AnyAsync(x => x.Id != id && x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Listing type code '{code}' already exists.");

        entity.Update(code, request.Name, request.IsActive);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetListingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ListingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteListingTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ListingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.Properties.AnyAsync(p => p.ListingTypeId == id && p.DeletedAt == null, cancellationToken))
            throw new InvalidOperationException("Cannot delete listing type because it is in use. Deactivate it instead.");
        _context.ListingTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Property Statuses
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetPropertyStatusesAsync(CancellationToken cancellationToken = default) =>
        await _context.PropertyStatuses
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreatePropertyStatusAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new ArgumentException("Property status code is required.");
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Property status name is required.");

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.PropertyStatuses.AnyAsync(x => x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Property status code '{code}' already exists.");

        var maxId = await _context.PropertyStatuses.MaxAsync(x => (short?)x.Id, cancellationToken) ?? 0;
        var entity = new PropertyStatus
        {
            Id = (short)(maxId + 1),
            Code = code,
            Name = request.Name.Trim(),
            IsActive = request.IsActive
        };
        await _context.PropertyStatuses.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdatePropertyStatusAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new ArgumentException("Property status code is required.");
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Property status name is required.");

        var entity = await _context.PropertyStatuses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _context.PropertyStatuses.AnyAsync(x => x.Id != id && x.Code.ToUpper() == code, cancellationToken))
            throw new InvalidOperationException($"Property status code '{code}' already exists.");

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.IsActive = request.IsActive;
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetPropertyStatusActiveAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PropertyStatuses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        entity.IsActive = isActive;
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeletePropertyStatusAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.PropertyStatuses.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.Properties.AnyAsync(p => p.Status == id && p.DeletedAt == null, cancellationToken))
            throw new InvalidOperationException("Cannot delete property status because it is in use. Deactivate it instead.");
        _context.PropertyStatuses.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Apartment Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetApartmentTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.ApartmentTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreateApartmentTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.ApartmentTypes.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Apartment type code '{code}' already exists.");

        var entity = ApartmentType.Create(code, request.Name);
        if (!request.IsActive) entity.Deactivate();
        await _context.ApartmentTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdateApartmentTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ApartmentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.ApartmentTypes.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Apartment type code '{code}' already exists.");

        entity.Update(code, request.Name);
        if (request.IsActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetApartmentTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ApartmentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteApartmentTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ApartmentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.ApartmentDetails.AnyAsync(a => a.ApartmentTypeId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete apartment type because it is in use. Deactivate it instead.");
        _context.ApartmentTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Furnishing Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetFurnishingTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.FurnishingTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreateFurnishingTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.FurnishingTypes.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Furnishing type code '{code}' already exists.");

        var entity = FurnishingType.Create(code, request.Name);
        if (!request.IsActive) entity.Deactivate();
        await _context.FurnishingTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdateFurnishingTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.FurnishingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.FurnishingTypes.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Furnishing type code '{code}' already exists.");

        entity.Update(code, request.Name);
        if (request.IsActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetFurnishingTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.FurnishingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteFurnishingTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.FurnishingTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.ApartmentDetails.AnyAsync(a => a.FurnishingTypeId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete furnishing type because it is in use. Deactivate it instead.");
        _context.FurnishingTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // View Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<SimpleMasterResponse>> GetViewTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.ViewTypes
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SimpleMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync(cancellationToken);

    public async Task<SimpleMasterResponse> CreateViewTypeAsync(UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.ViewTypes.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"View type code '{code}' already exists.");

        var entity = ViewType.Create(code, request.Name);
        if (!request.IsActive) entity.Deactivate();
        await _context.ViewTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<SimpleMasterResponse?> UpdateViewTypeAsync(short id, UpsertSimpleMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ViewTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.ViewTypes.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"View type code '{code}' already exists.");

        entity.Update(code, request.Name);
        if (request.IsActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return new SimpleMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive };
    }

    public async Task<bool> SetViewTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ViewTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteViewTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.ViewTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.ApartmentDetails.AnyAsync(a => a.ViewTypeId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete view type because it is in use. Deactivate it instead.");
        _context.ViewTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Ownership Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<OrderedMasterResponse>> GetOwnershipTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.OwnershipTypes
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new OrderedMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive, DisplayOrder = x.DisplayOrder })
            .ToListAsync(cancellationToken);

    public async Task<OrderedMasterResponse> CreateOwnershipTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.OwnershipTypes.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Ownership type code '{code}' already exists.");

        var maxId = await _context.OwnershipTypes.MaxAsync(x => (short?)x.Id, cancellationToken) ?? 0;
        var entity = OwnershipType.Create((short)(maxId + 1), code, request.Name, request.DisplayOrder);
        if (!request.IsActive) entity.Deactivate();
        await _context.OwnershipTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new OrderedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<OrderedMasterResponse?> UpdateOwnershipTypeAsync(short id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.OwnershipTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.OwnershipTypes.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Ownership type code '{code}' already exists.");

        entity.Update(code, request.Name, request.IsActive, request.DisplayOrder);
        await _context.SaveChangesAsync(cancellationToken);
        return new OrderedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<bool> SetOwnershipTypeStatusAsync(short id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.OwnershipTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteOwnershipTypeAsync(short id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.OwnershipTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.PropertyLegalDetails.AnyAsync(l => l.OwnershipType == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete ownership type because it is in use. Deactivate it instead.");
        _context.OwnershipTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Document Types
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<OrderedMasterResponse>> GetDocumentTypesAsync(CancellationToken cancellationToken = default) =>
        await _context.DocumentTypes
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new OrderedMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, IsActive = x.IsActive, DisplayOrder = x.DisplayOrder })
            .ToListAsync(cancellationToken);

    public async Task<OrderedMasterResponse> CreateDocumentTypeAsync(UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.DocumentTypes.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Document type code '{code}' already exists.");

        var entity = DocumentType.Create(code, request.Name, request.DisplayOrder);
        if (!request.IsActive) entity.Deactivate();
        await _context.DocumentTypes.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new OrderedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<OrderedMasterResponse?> UpdateDocumentTypeAsync(int id, UpsertOrderedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.DocumentTypes.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Document type code '{code}' already exists.");

        entity.Update(code, request.Name, request.IsActive, request.DisplayOrder);
        await _context.SaveChangesAsync(cancellationToken);
        return new OrderedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<bool> SetDocumentTypeStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteDocumentTypeAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.DocumentTypes.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.PropertyDocuments.AnyAsync(d => d.DocumentTypeId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete document type because it is in use. Deactivate it instead.");
        _context.DocumentTypes.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Features
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<CategorizedMasterResponse>> GetFeaturesAsync(CancellationToken cancellationToken = default) =>
        await _context.Features
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new CategorizedMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, Category = x.Category, IsActive = x.IsActive, DisplayOrder = x.DisplayOrder })
            .ToListAsync(cancellationToken);

    public async Task<CategorizedMasterResponse> CreateFeatureAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        if (await _context.Features.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Feature code '{code}' already exists.");

        var entity = Feature.Create(code, request.Name, request.Category, request.IsActive, request.DisplayOrder);
        await _context.Features.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategorizedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, Category = entity.Category, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<CategorizedMasterResponse?> UpdateFeatureAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Features.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.Features.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Feature code '{code}' already exists.");

        entity.Update(code, request.Name, request.Category, request.IsActive, request.DisplayOrder);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategorizedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, Category = entity.Category, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<bool> SetFeatureStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Features.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteFeatureAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Features.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.PropertyFeatures.AnyAsync(f => f.FeatureId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete feature because it is in use. Deactivate it instead.");
        _context.Features.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Amenities
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<CategorizedMasterResponse>> GetAmenitiesAsync(CancellationToken cancellationToken = default) =>
        await _context.Amenities
            .AsNoTracking()
            .OrderBy(x => x.DisplayOrder)
            .ThenBy(x => x.Name)
            .Select(x => new CategorizedMasterResponse { Id = x.Id, Code = x.Code, Name = x.Name, Category = x.Category, IsActive = x.IsActive, DisplayOrder = x.DisplayOrder })
            .ToListAsync(cancellationToken);

    public async Task<CategorizedMasterResponse> CreateAmenityAsync(UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Code))
            throw new ArgumentException("Amenity code is required.");
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ArgumentException("Amenity name is required.");

        var code = request.Code.Trim();
        if (await _context.Amenities.AnyAsync(x => x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Amenity code '{code}' already exists.");

        var entity = Amenity.Create(code, request.Name, request.Category, request.IsActive, request.DisplayOrder);
        await _context.Amenities.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategorizedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, Category = entity.Category, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<CategorizedMasterResponse?> UpdateAmenityAsync(int id, UpsertCategorizedMasterRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Amenities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var code = request.Code.Trim();
        if (await _context.Amenities.AnyAsync(x => x.Id != id && x.Code.ToLower() == code.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Amenity code '{code}' already exists.");

        entity.Update(code, request.Name, request.Category, request.IsActive, request.DisplayOrder);
        await _context.SaveChangesAsync(cancellationToken);
        return new CategorizedMasterResponse { Id = entity.Id, Code = entity.Code, Name = entity.Name, Category = entity.Category, IsActive = entity.IsActive, DisplayOrder = entity.DisplayOrder };
    }

    public async Task<bool> SetAmenityStatusAsync(int id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Amenities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAmenityAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Amenities.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.PropertyAmenities.AnyAsync(a => a.AmenityId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete amenity because it is in use. Deactivate it instead.");
        _context.Amenities.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    // ------------------------------------------------------------
    // Condominiums
    // ------------------------------------------------------------

    public async Task<IReadOnlyList<AdminCondominiumResponse>> GetCondominiumsAsync(short? districtId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.Condominiums.AsNoTracking();
        if (districtId.HasValue && districtId.Value > 0)
            query = query.Where(x => x.DistrictId == districtId.Value);

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new AdminCondominiumResponse
            {
                Id = x.Id,
                Name = x.Name,
                Address = x.Address,
                DistrictId = x.DistrictId,
                DeveloperName = x.DeveloperName,
                TotalFloors = x.TotalFloors,
                Latitude = x.Latitude,
                Longitude = x.Longitude,
                IsActive = x.IsActive,
                CreatedAt = x.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminCondominiumResponse> CreateCondominiumAsync(UpsertCondominiumRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (request.DistrictId.HasValue &&
            !await _context.Districts.AnyAsync(d => d.Id == request.DistrictId.Value, cancellationToken))
            throw new ArgumentException("Please select a valid district.");
        if (await _context.Condominiums.AnyAsync(x => x.Name.ToLower() == name.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Condominium '{name}' already exists.");

        var entity = Condominium.Create(
            name,
            request.Address,
            request.DistrictId,
            request.DeveloperName,
            request.TotalFloors,
            request.Latitude,
            request.Longitude);
        if (!request.IsActive) entity.Deactivate();

        await _context.Condominiums.AddAsync(entity, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        return new AdminCondominiumResponse
        {
            Id = entity.Id,
            Name = entity.Name,
            Address = entity.Address,
            DistrictId = entity.DistrictId,
            DeveloperName = entity.DeveloperName,
            TotalFloors = entity.TotalFloors,
            Latitude = entity.Latitude,
            Longitude = entity.Longitude,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt
        };
    }

    public async Task<AdminCondominiumResponse?> UpdateCondominiumAsync(Guid id, UpsertCondominiumRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Condominiums.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return null;

        var name = request.Name.Trim();
        if (await _context.Condominiums.AnyAsync(x => x.Id != id && x.Name.ToLower() == name.ToLower(), cancellationToken))
            throw new InvalidOperationException($"Condominium '{name}' already exists.");
        if (request.DistrictId.HasValue &&
            !await _context.Districts.AnyAsync(d => d.Id == request.DistrictId.Value, cancellationToken))
            throw new ArgumentException("Please select a valid district.");

        entity.Update(
            name,
            request.Address,
            request.DistrictId,
            request.DeveloperName,
            request.TotalFloors,
            request.Latitude,
            request.Longitude);
        if (request.IsActive) entity.Activate(); else entity.Deactivate();

        await _context.SaveChangesAsync(cancellationToken);

        return new AdminCondominiumResponse
        {
            Id = entity.Id,
            Name = entity.Name,
            Address = entity.Address,
            DistrictId = entity.DistrictId,
            DeveloperName = entity.DeveloperName,
            TotalFloors = entity.TotalFloors,
            Latitude = entity.Latitude,
            Longitude = entity.Longitude,
            IsActive = entity.IsActive,
            CreatedAt = entity.CreatedAt
        };
    }

    public async Task<bool> SetCondominiumStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Condominiums.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (isActive) entity.Activate(); else entity.Deactivate();
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteCondominiumAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _context.Condominiums.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return false;
        if (await _context.ApartmentDetails.AnyAsync(a => a.CondominiumId == id, cancellationToken))
            throw new InvalidOperationException("Cannot delete condominium because it is referenced by apartment details. Deactivate it instead.");
        _context.Condominiums.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
        return true;
    }
}
