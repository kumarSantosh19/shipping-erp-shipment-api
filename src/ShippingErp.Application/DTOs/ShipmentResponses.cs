using ShippingErp.Domain.Enums;

namespace ShippingErp.Application.DTOs;

public sealed record ShipmentStatusHistoryResponse(
    Guid Id,
    ShipmentStatus? PreviousStatus,
    ShipmentStatus NewStatus,
    DateTimeOffset ChangedAt,
    string ChangedByEmployeeId,
    string? Remarks);

public sealed record ShipmentResponse(
    Guid Id,
    string ShipmentNumber,
    string CustomerName,
    string Origin,
    string Destination,
    ShipmentMode Mode,
    ShipmentStatus Status,
    decimal EstimatedRevenue,
    decimal EstimatedCost,
    decimal EstimatedProfit,
    string BranchId,
    string AssignedEmployeeId,
    DateTimeOffset ExpectedDepartureDate,
    DateTimeOffset ExpectedArrivalDate,
    bool IsDelayed,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ShipmentStatusHistoryResponse> StatusHistory);

public sealed record ShipmentListItemResponse(
    Guid Id,
    string ShipmentNumber,
    string CustomerName,
    string Origin,
    string Destination,
    ShipmentMode Mode,
    ShipmentStatus Status,
    decimal EstimatedRevenue,
    decimal EstimatedCost,
    decimal EstimatedProfit,
    string BranchId,
    string AssignedEmployeeId,
    DateTimeOffset ExpectedDepartureDate,
    DateTimeOffset ExpectedArrivalDate,
    bool IsDelayed,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record ManagementSummaryResponse(
    int TotalShipments,
    IReadOnlyDictionary<string, int> ShipmentsByStatus,
    decimal TotalEstimatedRevenue,
    decimal TotalEstimatedCost,
    decimal TotalEstimatedProfit,
    int DelayedShipmentCount,
    DateTimeOffset AsOfUtc);
