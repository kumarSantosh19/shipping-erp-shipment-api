using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Infrastructure.Persistence.Configurations;

public sealed class ShipmentStatusHistoryConfiguration : IEntityTypeConfiguration<ShipmentStatusHistory>
{
    public void Configure(EntityTypeBuilder<ShipmentStatusHistory> builder)
    {
        builder.ToTable("ShipmentStatusHistories");

        builder.HasKey(h => h.Id);

        builder.Property(h => h.Id)
            .ValueGeneratedOnAdd();

        builder.Property(h => h.ShipmentId)
            .IsRequired();

        builder.Property(h => h.PreviousStatus)
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(h => h.NewStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(h => h.ChangedAt)
            .IsRequired();

        builder.Property(h => h.ChangedByEmployeeId)
            .IsRequired()
            .HasMaxLength(Shipment.MaxIdentifierLength);

        builder.Property(h => h.Remarks)
            .HasMaxLength(Shipment.MaxRemarksLength);

        builder.HasIndex(h => new { h.ShipmentId, h.ChangedAt });
    }
}
