using ShippingErp.Application.Common;
using ShippingErp.Application.DTOs;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Application.Interfaces;

public interface IShipmentRepository
{
    Task<Shipment?> GetByIdAsync(Guid id, bool includeHistory, bool asNoTracking, CancellationToken cancellationToken);
    Task<bool> ExistsByShipmentNumberAsync(string shipmentNumber, CancellationToken cancellationToken);
    Task<PagedResult<Shipment>> SearchAsync(ShipmentFilterRequest filter, CancellationToken cancellationToken);
    Task<ManagementSummaryResponse> GetSummaryAsync(DateTimeOffset asOfUtc, CancellationToken cancellationToken);
    Task AddAsync(Shipment shipment, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
