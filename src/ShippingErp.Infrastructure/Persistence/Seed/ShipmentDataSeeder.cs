using Microsoft.EntityFrameworkCore;
using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Enums;

namespace ShippingErp.Infrastructure.Persistence.Seed;

public static class ShipmentDataSeeder
{
    public static async Task SeedAsync(ShippingErpDbContext dbContext, TimeProvider timeProvider, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Shipments.AnyAsync(cancellationToken))
            return;

        var now = timeProvider.GetUtcNow();

        var s1 = Shipment.Create(
            "SHP-2026-00001", "Global Freight Co.", "Mumbai", "Rotterdam",
            ShipmentMode.Sea, 18500m, 12400m, "BR-MUM", "EMP-101",
            now.AddDays(-12), now.AddDays(-2), now.AddDays(-15), "EMP-101");
        s1.ChangeStatus(ShipmentStatus.Booked, "EMP-101", "Vessel space confirmed.", now.AddDays(-14));
        s1.ChangeStatus(ShipmentStatus.InTransit, "EMP-102", "Departed JNPT port.", now.AddDays(-12));

        var s2 = Shipment.Create(
            "SHP-2026-00002", "Apex Electronics", "Delhi", "Frankfurt",
            ShipmentMode.Air, 9200m, 6800m, "BR-DEL", "EMP-103",
            now.AddDays(2), now.AddDays(5), now.AddDays(-1), "EMP-103");
        s2.ChangeStatus(ShipmentStatus.Booked, "EMP-103", "AWB issued.", now);

        var s3 = Shipment.Create(
            "SHP-2026-00003", "Bharat Textiles", "Chennai", "Singapore",
            ShipmentMode.Sea, 14000m, 9500m, "BR-CHN", "EMP-104",
            now.AddDays(-20), now.AddDays(-10), now.AddDays(-22), "EMP-104");
        s3.ChangeStatus(ShipmentStatus.Booked, "EMP-104", "Booking confirmed.", now.AddDays(-21));
        s3.ChangeStatus(ShipmentStatus.InTransit, "EMP-104", "Shipped on MV Horizon.", now.AddDays(-20));
        s3.ChangeStatus(ShipmentStatus.CustomsClearance, "EMP-105", "Arrived at customs.", now.AddDays(-12));
        s3.ChangeStatus(ShipmentStatus.Delivered, "EMP-105", "Delivered to consignee.", now.AddDays(-10));
        s3.ChangeStatus(ShipmentStatus.Closed, "EMP-105", "Invoice settled and file closed.", now.AddDays(-9));

        var s4 = Shipment.Create(
            "SHP-2026-00004", "Metro Auto Parts", "Pune", "Ahmedabad",
            ShipmentMode.Road, 3200m, 2100m, "BR-PUN", "EMP-106",
            now.AddDays(-6), now.AddDays(-3), now.AddDays(-7), "EMP-106");
        s4.ChangeStatus(ShipmentStatus.Booked, "EMP-106", "Truck assigned.", now.AddDays(-6));
        s4.ChangeStatus(ShipmentStatus.InTransit, "EMP-106", "Left Pune warehouse.", now.AddDays(-5));
        s4.ChangeStatus(ShipmentStatus.CustomsClearance, "EMP-107", "Border checkpoint review.", now.AddDays(-4));

        var s5 = Shipment.Create(
            "SHP-2026-00005", "Nordic Traders", "Kolkata", "Dhaka",
            ShipmentMode.Rail, 5600m, 4100m, "BR-KOL", "EMP-108",
            now.AddDays(4), now.AddDays(8), now, "EMP-108");

        var s6 = Shipment.Create(
            "SHP-2026-00006", "Prime Pharma", "Hyderabad", "London",
            ShipmentMode.Air, 21000m, 15200m, "BR-HYD", "EMP-109",
            now.AddDays(3), now.AddDays(6), now.AddDays(-2), "EMP-109");
        s6.ChangeStatus(ShipmentStatus.Cancelled, "EMP-109", "Customer cancelled order prior to dispatch.", now.AddDays(-1));

        await dbContext.Shipments.AddRangeAsync([s1, s2, s3, s4, s5, s6], cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
