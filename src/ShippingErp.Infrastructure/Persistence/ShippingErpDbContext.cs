using Microsoft.EntityFrameworkCore;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Infrastructure.Persistence;

public class ShippingErpDbContext : DbContext
{
    public ShippingErpDbContext(DbContextOptions<ShippingErpDbContext> options) : base(options)
    {
    }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentStatusHistory> ShipmentStatusHistories => Set<ShipmentStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShippingErpDbContext).Assembly);
    }
}
