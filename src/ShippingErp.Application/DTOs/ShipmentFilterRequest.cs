using ShippingErp.Domain.Enums;

namespace ShippingErp.Application.DTOs;

public sealed record ShipmentFilterRequest(
    string? ShipmentNumber = null,
    string? CustomerName = null,
    string? Origin = null,
    string? Destination = null,
    ShipmentMode? Mode = null,
    ShipmentStatus? Status = null,
    string? BranchId = null,
    string? AssignedEmployeeId = null,
    DateTimeOffset? DepartureFrom = null,
    DateTimeOffset? DepartureTo = null,
    DateTimeOffset? ArrivalFrom = null,
    DateTimeOffset? ArrivalTo = null,
    string? SortBy = "createdAt",
    string? SortDirection = "desc",
    int Page = 1,
    int PageSize = 20);
