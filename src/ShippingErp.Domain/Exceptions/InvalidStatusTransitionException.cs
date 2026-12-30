using ShippingErp.Domain.Enums;

namespace ShippingErp.Domain.Exceptions;

public sealed class InvalidStatusTransitionException : Exception
{
    public ShipmentStatus CurrentStatus { get; }
    public ShipmentStatus TargetStatus { get; }

    public InvalidStatusTransitionException(ShipmentStatus currentStatus, ShipmentStatus targetStatus)
        : base($"Cannot transition shipment status from '{currentStatus}' to '{targetStatus}'.")
    {
        CurrentStatus = currentStatus;
        TargetStatus = targetStatus;
    }
}
