using ShippingErp.Domain.Enums;

namespace ShippingErp.Domain.Entities;

public sealed class ShipmentStatusHistory
{
    public int Id { get; private set; }
    public int ShipmentId { get; private set; }
    public ShipmentStatus? PreviousStatus { get; private set; }
    public ShipmentStatus NewStatus { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
    public string ChangedByEmployeeId { get; private set; } = string.Empty;
    public string? Remarks { get; private set; }

    private ShipmentStatusHistory()
    {
        // Required by EF Core
    }

    internal static ShipmentStatusHistory Create(
        ShipmentStatus? previousStatus,
        ShipmentStatus newStatus,
        DateTimeOffset changedAt,
        string changedByEmployeeId,
        string? remarks)
    {
        return new ShipmentStatusHistory
        {
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            ChangedAt = changedAt.ToUniversalTime(),
            ChangedByEmployeeId = changedByEmployeeId.Trim(),
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
        };
    }
}
