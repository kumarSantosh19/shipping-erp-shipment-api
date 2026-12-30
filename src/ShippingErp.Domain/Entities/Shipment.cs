using ShippingErp.Domain.Enums;
using ShippingErp.Domain.Exceptions;

namespace ShippingErp.Domain.Entities;

public sealed class Shipment
{
    public const int MaxShipmentNumberLength = 50;
    public const int MaxCustomerNameLength = 150;
    public const int MaxLocationLength = 120;
    public const int MaxIdentifierLength = 50;
    public const int MaxRemarksLength = 500;

    private static readonly IReadOnlyDictionary<ShipmentStatus, ShipmentStatus[]> AllowedTransitions =
        new Dictionary<ShipmentStatus, ShipmentStatus[]>
        {
            [ShipmentStatus.Draft] = [ShipmentStatus.Booked, ShipmentStatus.Cancelled],
            [ShipmentStatus.Booked] = [ShipmentStatus.InTransit, ShipmentStatus.Cancelled],
            [ShipmentStatus.InTransit] = [ShipmentStatus.CustomsClearance, ShipmentStatus.Cancelled],
            [ShipmentStatus.CustomsClearance] = [ShipmentStatus.Delivered, ShipmentStatus.Cancelled],
            [ShipmentStatus.Delivered] = [ShipmentStatus.Closed],
            [ShipmentStatus.Closed] = [],
            [ShipmentStatus.Cancelled] = []
        };

    private static readonly ShipmentStatus[] NonDelayableStatuses =
        [ShipmentStatus.Delivered, ShipmentStatus.Closed, ShipmentStatus.Cancelled];

    private readonly List<ShipmentStatusHistory> _statusHistory = [];

    public Guid Id { get; private set; }
    public string ShipmentNumber { get; private set; } = string.Empty;
    public string CustomerName { get; private set; } = string.Empty;
    public string Origin { get; private set; } = string.Empty;
    public string Destination { get; private set; } = string.Empty;
    public ShipmentMode Mode { get; private set; }
    public ShipmentStatus Status { get; private set; }
    public decimal EstimatedRevenue { get; private set; }
    public decimal EstimatedCost { get; private set; }
    public string BranchId { get; private set; } = string.Empty;
    public string AssignedEmployeeId { get; private set; } = string.Empty;
    public DateTimeOffset ExpectedDepartureDate { get; private set; }
    public DateTimeOffset ExpectedArrivalDate { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>
    /// Optimistic concurrency token managed by SQL Server rowversion.
    /// </summary>
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<ShipmentStatusHistory> StatusHistory => _statusHistory.AsReadOnly();

    public decimal EstimatedProfit => EstimatedRevenue - EstimatedCost;

    private Shipment()
    {
        // Required by EF Core
    }

    public static Shipment Create(
        string shipmentNumber,
        string customerName,
        string origin,
        string destination,
        ShipmentMode mode,
        decimal estimatedRevenue,
        decimal estimatedCost,
        string branchId,
        string assignedEmployeeId,
        DateTimeOffset expectedDepartureDate,
        DateTimeOffset expectedArrivalDate,
        DateTimeOffset utcNow,
        string? createdByEmployeeId = null)
    {
        ValidateRequiredText(shipmentNumber, nameof(shipmentNumber), MaxShipmentNumberLength);
        ValidateRequiredText(customerName, nameof(customerName), MaxCustomerNameLength);
        ValidateRequiredText(origin, nameof(origin), MaxLocationLength);
        ValidateRequiredText(destination, nameof(destination), MaxLocationLength);
        ValidateRequiredText(branchId, nameof(branchId), MaxIdentifierLength);
        ValidateRequiredText(assignedEmployeeId, nameof(assignedEmployeeId), MaxIdentifierLength);

        if (!Enum.IsDefined(mode))
            throw new DomainException($"Invalid shipment mode '{mode}'.");

        if (estimatedRevenue < 0)
            throw new DomainException("Estimated revenue cannot be negative.");

        if (estimatedCost < 0)
            throw new DomainException("Estimated cost cannot be negative.");

        var departureUtc = expectedDepartureDate.ToUniversalTime();
        var arrivalUtc = expectedArrivalDate.ToUniversalTime();

        if (arrivalUtc <= departureUtc)
            throw new DomainException("Expected arrival date must be later than expected departure date.");

        var nowUtc = utcNow.ToUniversalTime();
        var shipment = new Shipment
        {
            Id = Guid.NewGuid(),
            ShipmentNumber = shipmentNumber.Trim().ToUpperInvariant(),
            CustomerName = customerName.Trim(),
            Origin = origin.Trim(),
            Destination = destination.Trim(),
            Mode = mode,
            Status = ShipmentStatus.Draft,
            EstimatedRevenue = estimatedRevenue,
            EstimatedCost = estimatedCost,
            BranchId = branchId.Trim(),
            AssignedEmployeeId = assignedEmployeeId.Trim(),
            ExpectedDepartureDate = departureUtc,
            ExpectedArrivalDate = arrivalUtc,
            CreatedAt = nowUtc,
            UpdatedAt = nowUtc
        };

        var actor = string.IsNullOrWhiteSpace(createdByEmployeeId)
            ? shipment.AssignedEmployeeId
            : createdByEmployeeId;

        shipment._statusHistory.Add(ShipmentStatusHistory.Create(
            shipment.Id,
            previousStatus: null,
            newStatus: ShipmentStatus.Draft,
            changedAt: nowUtc,
            changedByEmployeeId: actor,
            remarks: "Shipment created."));

        return shipment;
    }

    public void ChangeStatus(
        ShipmentStatus newStatus,
        string changedByEmployeeId,
        string? remarks,
        DateTimeOffset utcNow)
    {
        if (!Enum.IsDefined(newStatus))
            throw new DomainException($"Invalid shipment status '{newStatus}'.");

        ValidateRequiredText(changedByEmployeeId, nameof(changedByEmployeeId), MaxIdentifierLength);

        if (remarks is not null && remarks.Trim().Length > MaxRemarksLength)
            throw new DomainException($"Remarks cannot exceed {MaxRemarksLength} characters.");

        if (!CanTransitionTo(newStatus))
            throw new InvalidStatusTransitionException(Status, newStatus);

        var previousStatus = Status;
        var nowUtc = utcNow.ToUniversalTime();

        Status = newStatus;
        UpdatedAt = nowUtc;

        _statusHistory.Add(ShipmentStatusHistory.Create(
            Id,
            previousStatus,
            newStatus,
            nowUtc,
            changedByEmployeeId,
            remarks));
    }

    public bool CanTransitionTo(ShipmentStatus targetStatus) =>
        AllowedTransitions.TryGetValue(Status, out var allowed) && allowed.Contains(targetStatus);

    public bool IsDelayed(DateTimeOffset asOfUtc) =>
        ExpectedArrivalDate < asOfUtc.ToUniversalTime() && !NonDelayableStatuses.Contains(Status);

    public static bool IsDelayableStatus(ShipmentStatus status) =>
        !NonDelayableStatuses.Contains(status);

    private static void ValidateRequiredText(string value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        if (value.Trim().Length > maxLength)
            throw new DomainException($"{fieldName} cannot exceed {maxLength} characters.");
    }
}
