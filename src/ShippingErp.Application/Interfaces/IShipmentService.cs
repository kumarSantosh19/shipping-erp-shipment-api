using ShippingErp.Application.Common;
using ShippingErp.Application.DTOs;

namespace ShippingErp.Application.Interfaces;

public interface IShipmentService
{
    Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken);
    Task<ShipmentResponse> GetShipmentByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<PagedResult<ShipmentListItemResponse>> SearchShipmentsAsync(ShipmentFilterRequest filter, CancellationToken cancellationToken);
    Task<ShipmentResponse> UpdateShipmentStatusAsync(Guid id, UpdateShipmentStatusRequest request, CancellationToken cancellationToken);
    Task<ManagementSummaryResponse> GetManagementSummaryAsync(CancellationToken cancellationToken);
}
