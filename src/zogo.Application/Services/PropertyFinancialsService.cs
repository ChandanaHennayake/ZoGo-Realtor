using zogo.Application.DTOs.Property.Financials;
using zogo.Application.Interfaces.Repositories;
using zogo.Application.Interfaces.Services;
using zogo.Domain.Entities.Property;

namespace zogo.Application.Services;

public sealed class PropertyFinancialsService : IPropertyFinancialsService
{
    private readonly IPropertyRepository _propertyRepository;
    private readonly IPropertyFinancialsRepository _propertyFinancialsRepository;
    private readonly IPropertyReapprovalService _reapprovalService;
    private readonly IUnitOfWork _unitOfWork;

    public PropertyFinancialsService(
        IPropertyRepository propertyRepository,
        IPropertyFinancialsRepository propertyFinancialsRepository,
        IPropertyReapprovalService reapprovalService,
        IUnitOfWork unitOfWork)
    {
        _propertyRepository = propertyRepository;
        _propertyFinancialsRepository = propertyFinancialsRepository;
        _reapprovalService = reapprovalService;
        _unitOfWork = unitOfWork;
    }

    public async Task<GetPropertyFinancialsResponse> CreateAsync(
        Guid userId,
        Guid propertyId,
        CreatePropertyFinancialsRequest request,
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

        var existing = await _propertyFinancialsRepository.GetByPropertyIdAsync(propertyId, cancellationToken);
        if (existing is not null)
        {
            var changed = GetChangedFinancialFields(
                existing,
                request.MaintenanceFee,
                request.MaintenanceFeePeriod,
                request.SinkingFundAmount,
                request.SinkingFundPeriod,
                request.BillsUpToDate,
                request.HasOutstandingCharges,
                request.OutstandingAmount,
                request.OutstandingDescription);

            changed.AddRange(GetChangedRentalFields(existing, request.SecurityDeposit, request.MinRentalPeriod, request.MinRentalPeriodUnit, request.AvailableFrom));
            existing.Update(request.MaintenanceFee, request.MaintenanceFeePeriod, request.SinkingFundAmount, request.SinkingFundPeriod, request.BillsUpToDate, request.HasOutstandingCharges, request.OutstandingAmount, request.OutstandingDescription);
            existing.SetRentalTerms(request.SecurityDeposit, request.MinRentalPeriod, request.MinRentalPeriodUnit, request.AvailableFrom);
            if (changed.Count > 0)
            {
                await _reapprovalService.HandlePublishedPropertyEditAsync(
                    property,
                    userId,
                    $"Financials ({string.Join(", ", changed)})",
                    cancellationToken);
            }
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return MapToResponse(existing);
        }

        var financials = PropertyFinancials.Create(
            propertyId,
            request.MaintenanceFee,
            request.MaintenanceFeePeriod,
            request.SinkingFundAmount,
            request.SinkingFundPeriod,
            request.BillsUpToDate,
            request.HasOutstandingCharges,
            request.OutstandingAmount,
            request.OutstandingDescription);

        financials.SetRentalTerms(request.SecurityDeposit, request.MinRentalPeriod, request.MinRentalPeriodUnit, request.AvailableFrom);

        await _propertyFinancialsRepository.AddAsync(
            financials,
            cancellationToken);

        await _reapprovalService.HandlePublishedPropertyEditAsync(property, userId, "Financials", cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(financials);
    }

    public async Task<GetPropertyFinancialsResponse?> GetByPropertyIdAsync(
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

        var financials = await _propertyFinancialsRepository
            .GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        return financials is null
            ? null
            : MapToResponse(financials);
    }

    public async Task<GetPropertyFinancialsResponse> UpdateAsync(
        Guid userId,
        Guid propertyId,
        UpdatePropertyFinancialsRequest request,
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

        var financials = await _propertyFinancialsRepository
            .GetByPropertyIdAsync(
                propertyId,
                cancellationToken);

        if (financials is null)
            throw new KeyNotFoundException(
                "Financial information not found for this property.");

        var changed = GetChangedFinancialFields(
            financials,
            request.MaintenanceFee,
            request.MaintenanceFeePeriod,
            request.SinkingFundAmount,
            request.SinkingFundPeriod,
            request.BillsUpToDate,
            request.HasOutstandingCharges,
            request.OutstandingAmount,
            request.OutstandingDescription);

        changed.AddRange(GetChangedRentalFields(financials, request.SecurityDeposit, request.MinRentalPeriod, request.MinRentalPeriodUnit, request.AvailableFrom));
        financials.SetRentalTerms(request.SecurityDeposit, request.MinRentalPeriod, request.MinRentalPeriodUnit, request.AvailableFrom);

        financials.Update(
            request.MaintenanceFee,
            request.MaintenanceFeePeriod,
            request.SinkingFundAmount,
            request.SinkingFundPeriod,
            request.BillsUpToDate,
            request.HasOutstandingCharges,
            request.OutstandingAmount,
            request.OutstandingDescription);

        if (changed.Count > 0)
        {
            await _reapprovalService.HandlePublishedPropertyEditAsync(
                property,
                userId,
                $"Financials ({string.Join(", ", changed)})",
                cancellationToken);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return MapToResponse(financials);
    }

    private static List<string> GetChangedFinancialFields(
        PropertyFinancials existing,
        decimal? maintenanceFee,
        short? maintenanceFeePeriod,
        decimal? sinkingFundAmount,
        short? sinkingFundPeriod,
        bool? billsUpToDate,
        bool hasOutstandingCharges,
        decimal? outstandingAmount,
        string? outstandingDescription)
    {
        var changed = new List<string>();
        if (existing.MaintenanceFee != maintenanceFee || existing.MaintenanceFeePeriod != maintenanceFeePeriod)
            changed.Add("Maintenance Fee");
        if (existing.SinkingFundAmount != sinkingFundAmount || existing.SinkingFundPeriod != sinkingFundPeriod)
            changed.Add("Sinking Fund");
        if (existing.BillsUpToDate != billsUpToDate)
            changed.Add("Bills Status");
        var normDesc = string.IsNullOrWhiteSpace(outstandingDescription) ? null : outstandingDescription.Trim();
        var existDesc = string.IsNullOrWhiteSpace(existing.OutstandingDescription) ? null : existing.OutstandingDescription.Trim();
        if (existing.HasOutstandingCharges != hasOutstandingCharges ||
            existing.OutstandingAmount != outstandingAmount ||
            !string.Equals(existDesc, normDesc, StringComparison.Ordinal))
            changed.Add("Outstanding Dues");
        return changed;
    }

    private static GetPropertyFinancialsResponse MapToResponse(
        PropertyFinancials financials)
    {
        return new GetPropertyFinancialsResponse
        {
            PropertyId = financials.PropertyId,
            MaintenanceFee = financials.MaintenanceFee,
            MaintenanceFeePeriod = financials.MaintenanceFeePeriod,
            SinkingFundAmount = financials.SinkingFundAmount,
            SinkingFundPeriod = financials.SinkingFundPeriod,
            BillsUpToDate = financials.BillsUpToDate,
            HasOutstandingCharges = financials.HasOutstandingCharges,
            OutstandingAmount = financials.OutstandingAmount,
            OutstandingDescription = financials.OutstandingDescription,
            SecurityDeposit = financials.SecurityDeposit,
            MinRentalPeriod = financials.MinRentalPeriod,
            MinRentalPeriodUnit = financials.MinRentalPeriodUnit,
            AvailableFrom = financials.AvailableFrom
        };
    }

    private static IEnumerable<string> GetChangedRentalFields(
        PropertyFinancials existing, decimal? deposit, short? period, short? periodUnit, DateOnly? availableFrom)
    {
        if (existing.SecurityDeposit != deposit)
            yield return "Security Deposit";
        if (existing.MinRentalPeriod != period || (period is not null && existing.MinRentalPeriodUnit != (periodUnit ?? 2)))
            yield return "Minimum Rental Period";
        if (existing.AvailableFrom != availableFrom)
            yield return "Available From";
    }
}
