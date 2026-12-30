using Microsoft.EntityFrameworkCore;
using ShippingErp.Application.Interfaces;
using ShippingErp.Infrastructure.Persistence;

namespace ShippingErp.Infrastructure.Services;

public sealed class ShipmentNumberGenerator : IShipmentNumberGenerator
{
    private readonly ShippingErpDbContext _dbContext;
    private readonly TimeProvider _timeProvider;

    public ShipmentNumberGenerator(ShippingErpDbContext dbContext, TimeProvider timeProvider)
    {
        _dbContext = dbContext;
        _timeProvider = timeProvider;
    }

    public async Task<string> GenerateAsync(CancellationToken cancellationToken)
    {
        var year = _timeProvider.GetUtcNow().Year;
        var prefix = $"SHP-{year}-";

        // Generate a collision-free shipment number.
        // In high-volume production, replace with a SQL Server SEQUENCE object.
        var existingCount = await _dbContext.Shipments
            .AsNoTracking()
            .CountAsync(s => s.ShipmentNumber.StartsWith(prefix), cancellationToken);

        var candidate = $"{prefix}{(existingCount + 1):D5}";
        while (await _dbContext.Shipments.AsNoTracking().AnyAsync(s => s.ShipmentNumber == candidate, cancellationToken))
        {
            existingCount++;
            candidate = $"{prefix}{(existingCount + 1):D5}";
        }

        return candidate;
    }
}
