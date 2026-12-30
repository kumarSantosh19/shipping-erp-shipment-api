using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShippingErp.Domain.Entities;

namespace ShippingErp.Infrastructure.Persistence.Configurations;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.ToTable("Shipments", table =>
        {
            table.HasCheckConstraint("CK_Shipments_EstimatedRevenue_NonNegative", "[EstimatedRevenue] >= 0");
            table.HasCheckConstraint("CK_Shipments_EstimatedCost_NonNegative", "[EstimatedCost] >= 0");
            table.HasCheckConstraint("CK_Shipments_ArrivalAfterDeparture", "[ExpectedArrivalDate] > [ExpectedDepartureDate]");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.ShipmentNumber)
            .IsRequired()
            .HasMaxLength(Shipment.MaxShipmentNumberLength);

        builder.Property(s => s.CustomerName)
            .IsRequired()
            .HasMaxLength(Shipment.MaxCustomerNameLength);

        builder.Property(s => s.Origin)
            .IsRequired()
            .HasMaxLength(Shipment.MaxLocationLength);

        builder.Property(s => s.Destination)
            .IsRequired()
            .HasMaxLength(Shipment.MaxLocationLength);

        builder.Property(s => s.Mode)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(s => s.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(s => s.EstimatedRevenue)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(s => s.EstimatedCost)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(s => s.BranchId)
            .IsRequired()
            .HasMaxLength(Shipment.MaxIdentifierLength);

        builder.Property(s => s.AssignedEmployeeId)
            .IsRequired()
            .HasMaxLength(Shipment.MaxIdentifierLength);

        builder.Property(s => s.ExpectedDepartureDate)
            .IsRequired();

        builder.Property(s => s.ExpectedArrivalDate)
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        builder.Property(s => s.UpdatedAt)
            .IsRequired();

        builder.Property(s => s.RowVersion)
            .IsRowVersion();

        builder.Ignore(s => s.EstimatedProfit);

        // Unique business key + indexes for common filters, sorting, and management summary
        builder.HasIndex(s => s.ShipmentNumber).IsUnique();
        builder.HasIndex(s => s.Status);
        builder.HasIndex(s => s.BranchId);
        builder.HasIndex(s => s.Mode);
        builder.HasIndex(s => s.ExpectedArrivalDate);
        builder.HasIndex(s => s.ExpectedDepartureDate);
        builder.HasIndex(s => s.CreatedAt);

        builder.HasMany(s => s.StatusHistory)
            .WithOne()
            .HasForeignKey(h => h.ShipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(s => s.StatusHistory)
            .HasField("_statusHistory")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
