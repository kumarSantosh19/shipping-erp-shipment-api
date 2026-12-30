using ShippingErp.Domain.Enums;

namespace ShippingErp.Application.DTOs;

public sealed record UpdateShipmentStatusRequest(
    ShipmentStatus NewStatus,
    string ChangedByEmployeeId,
    string? Remarks);
