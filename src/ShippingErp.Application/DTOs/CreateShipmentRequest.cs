using ShippingErp.Domain.Enums;

namespace ShippingErp.Application.DTOs;

public sealed record CreateShipmentRequest(
    string? ShipmentNumber,
    string CustomerName,
    string Origin,
    string Destination,
    ShipmentMode Mode,
    decimal EstimatedRevenue,
    decimal EstimatedCost,
    string BranchId,
    string AssignedEmployeeId,
    DateTimeOffset ExpectedDepartureDate,
    DateTimeOffset ExpectedArrivalDate);
