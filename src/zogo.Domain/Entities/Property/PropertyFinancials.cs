namespace zogo.Domain.Entities.Property;

public class PropertyFinancials
{
    private PropertyFinancials()
    {
    }

    public Guid PropertyId { get; private set; }

    public decimal? MaintenanceFee { get; private set; }

    public short? MaintenanceFeePeriod { get; private set; }

    public decimal? SinkingFundAmount { get; private set; }

    public short? SinkingFundPeriod { get; private set; }

    public bool? BillsUpToDate { get; private set; }

    public bool HasOutstandingCharges { get; private set; }

    public decimal? OutstandingAmount { get; private set; }

    public string? OutstandingDescription { get; private set; }

    // ---- rental terms (rent / lease listings) ----

    public decimal? SecurityDeposit { get; private set; }

    public short? MinRentalPeriod { get; private set; }

    /// <summary>1 = weeks, 2 = months, 3 = years.</summary>
    public short? MinRentalPeriodUnit { get; private set; }

    public DateOnly? AvailableFrom { get; private set; }

    public void SetRentalTerms(decimal? securityDeposit, short? minRentalPeriod, short? minRentalPeriodUnit, DateOnly? availableFrom)
    {
        if (securityDeposit is < 0) throw new ArgumentException("Security deposit cannot be negative.", nameof(securityDeposit));
        if (minRentalPeriod is < 1 or > 260) throw new ArgumentException("Minimum rental period is not valid.", nameof(minRentalPeriod));
        if (minRentalPeriodUnit is not null and not (1 or 2 or 3)) throw new ArgumentException("Rental period unit must be weeks, months or years.", nameof(minRentalPeriodUnit));

        SecurityDeposit = securityDeposit;
        MinRentalPeriod = minRentalPeriod;
        MinRentalPeriodUnit = minRentalPeriod is null ? null : (minRentalPeriodUnit ?? 2);
        AvailableFrom = availableFrom;
    }

    public static PropertyFinancials Create(
        Guid propertyId,
        decimal? maintenanceFee,
        short? maintenanceFeePeriod,
        decimal? sinkingFundAmount,
        short? sinkingFundPeriod,
        bool? billsUpToDate,
        bool hasOutstandingCharges,
        decimal? outstandingAmount,
        string? outstandingDescription)
    {
        if (propertyId == Guid.Empty)
            throw new ArgumentException(
                "Property ID is required.",
                nameof(propertyId));

        if (maintenanceFee.HasValue && maintenanceFee.Value < 0)
            throw new ArgumentException(
                "Maintenance fee cannot be negative.",
                nameof(maintenanceFee));

        if (sinkingFundAmount.HasValue && sinkingFundAmount.Value < 0)
            throw new ArgumentException(
                "Sinking fund amount cannot be negative.",
                nameof(sinkingFundAmount));

        if (outstandingAmount.HasValue && outstandingAmount.Value < 0)
            throw new ArgumentException(
                "Outstanding amount cannot be negative.",
                nameof(outstandingAmount));

        if (!hasOutstandingCharges && outstandingAmount.HasValue)
            throw new ArgumentException(
                "Outstanding amount cannot be provided when there are no outstanding charges.",
                nameof(outstandingAmount));

        return new PropertyFinancials
        {
            PropertyId = propertyId,
            MaintenanceFee = maintenanceFee,
            MaintenanceFeePeriod = maintenanceFeePeriod,
            SinkingFundAmount = sinkingFundAmount,
            SinkingFundPeriod = sinkingFundPeriod,
            BillsUpToDate = billsUpToDate,
            HasOutstandingCharges = hasOutstandingCharges,
            OutstandingAmount = outstandingAmount,
            OutstandingDescription =
                string.IsNullOrWhiteSpace(outstandingDescription)
                    ? null
                    : outstandingDescription.Trim()
        };
    }

    public void Update(
        decimal? maintenanceFee,
        short? maintenanceFeePeriod,
        decimal? sinkingFundAmount,
        short? sinkingFundPeriod,
        bool? billsUpToDate,
        bool hasOutstandingCharges,
        decimal? outstandingAmount,
        string? outstandingDescription)
    {
        if (maintenanceFee.HasValue && maintenanceFee.Value < 0)
            throw new ArgumentException(
                "Maintenance fee cannot be negative.",
                nameof(maintenanceFee));

        if (sinkingFundAmount.HasValue && sinkingFundAmount.Value < 0)
            throw new ArgumentException(
                "Sinking fund amount cannot be negative.",
                nameof(sinkingFundAmount));

        if (outstandingAmount.HasValue && outstandingAmount.Value < 0)
            throw new ArgumentException(
                "Outstanding amount cannot be negative.",
                nameof(outstandingAmount));

        if (!hasOutstandingCharges && outstandingAmount.HasValue)
            throw new ArgumentException(
                "Outstanding amount cannot be provided when there are no outstanding charges.",
                nameof(outstandingAmount));

        MaintenanceFee = maintenanceFee;
        MaintenanceFeePeriod = maintenanceFeePeriod;
        SinkingFundAmount = sinkingFundAmount;
        SinkingFundPeriod = sinkingFundPeriod;
        BillsUpToDate = billsUpToDate;
        HasOutstandingCharges = hasOutstandingCharges;
        OutstandingAmount = outstandingAmount;

        OutstandingDescription =
            string.IsNullOrWhiteSpace(outstandingDescription)
                ? null
                : outstandingDescription.Trim();
    }
}