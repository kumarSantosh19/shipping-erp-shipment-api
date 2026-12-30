using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Enums;
using ShippingErp.Domain.Exceptions;

namespace ShippingErp.Tests.Domain;

public sealed class ShipmentWorkflowTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_WithValidData_SetsDraftStatusProfitAndInitialHistory()
    {
        var shipment = Shipment.Create(
            shipmentNumber: "shp-2026-00001",
            customerName: "Acme Logistics",
            origin: "Mumbai",
            destination: "Dubai",
            mode: ShipmentMode.Sea,
            estimatedRevenue: 12000m,
            estimatedCost: 8500m,
            branchId: "BR-MUM",
            assignedEmployeeId: "EMP-101",
            expectedDepartureDate: Now.AddDays(1),
            expectedArrivalDate: Now.AddDays(6),
            utcNow: Now);

        Assert.Equal("SHP-2026-00001", shipment.ShipmentNumber);
        Assert.Equal(ShipmentStatus.Draft, shipment.Status);
        Assert.Equal(3500m, shipment.EstimatedProfit);
        Assert.Equal(Now, shipment.CreatedAt);
        Assert.Equal(Now, shipment.UpdatedAt);

        var initialHistory = Assert.Single(shipment.StatusHistory);
        Assert.Null(initialHistory.PreviousStatus);
        Assert.Equal(ShipmentStatus.Draft, initialHistory.NewStatus);
        Assert.Equal("EMP-101", initialHistory.ChangedByEmployeeId);
    }

    [Theory]
    [InlineData(5, 5)] // equal
    [InlineData(5, 3)] // arrival before departure
    public void Create_WhenArrivalNotAfterDeparture_ThrowsDomainException(int departureDays, int arrivalDays)
    {
        Assert.Throws<DomainException>(() => Shipment.Create(
            shipmentNumber: "SHP-2026-00002",
            customerName: "Acme Logistics",
            origin: "Delhi",
            destination: "London",
            mode: ShipmentMode.Air,
            estimatedRevenue: 5000m,
            estimatedCost: 3000m,
            branchId: "BR-DEL",
            assignedEmployeeId: "EMP-102",
            expectedDepartureDate: Now.AddDays(departureDays),
            expectedArrivalDate: Now.AddDays(arrivalDays),
            utcNow: Now));
    }

    [Theory]
    [InlineData(-1, 100)]
    [InlineData(100, -1)]
    public void Create_WhenRevenueOrCostIsNegative_ThrowsDomainException(decimal revenue, decimal cost)
    {
        Assert.Throws<DomainException>(() => Shipment.Create(
            shipmentNumber: "SHP-2026-00003",
            customerName: "Acme Logistics",
            origin: "Pune",
            destination: "Chennai",
            mode: ShipmentMode.Road,
            estimatedRevenue: revenue,
            estimatedCost: cost,
            branchId: "BR-PUN",
            assignedEmployeeId: "EMP-103",
            expectedDepartureDate: Now.AddDays(1),
            expectedArrivalDate: Now.AddDays(3),
            utcNow: Now));
    }

    [Fact]
    public void ChangeStatus_ValidForwardFlow_RecordsFullHistory()
    {
        var shipment = CreateSampleShipment();

        shipment.ChangeStatus(ShipmentStatus.Booked, "EMP-101", "Booked with carrier", Now.AddHours(1));
        shipment.ChangeStatus(ShipmentStatus.InTransit, "EMP-102", "Left port", Now.AddHours(2));
        shipment.ChangeStatus(ShipmentStatus.CustomsClearance, "EMP-103", null, Now.AddHours(3));
        shipment.ChangeStatus(ShipmentStatus.Delivered, "EMP-104", "POD signed", Now.AddHours(4));
        shipment.ChangeStatus(ShipmentStatus.Closed, "EMP-105", "Settled", Now.AddHours(5));

        Assert.Equal(ShipmentStatus.Closed, shipment.Status);
        Assert.Equal(6, shipment.StatusHistory.Count);
        Assert.Contains(shipment.StatusHistory, h =>
            h.PreviousStatus == ShipmentStatus.Draft &&
            h.NewStatus == ShipmentStatus.Booked &&
            h.Remarks == "Booked with carrier");
    }

    [Fact]
    public void ChangeStatus_InvalidTransition_ThrowsInvalidStatusTransitionException()
    {
        var shipment = CreateSampleShipment();

        var ex = Assert.Throws<InvalidStatusTransitionException>(() =>
            shipment.ChangeStatus(ShipmentStatus.Delivered, "EMP-101", "Skip steps", Now.AddHours(1)));

        Assert.Equal(ShipmentStatus.Draft, ex.CurrentStatus);
        Assert.Equal(ShipmentStatus.Delivered, ex.TargetStatus);
    }

    [Theory]
    [InlineData(ShipmentStatus.Closed)]
    [InlineData(ShipmentStatus.Cancelled)]
    public void ChangeStatus_FromTerminalStatus_ThrowsInvalidStatusTransitionException(ShipmentStatus terminalStatus)
    {
        var shipment = CreateSampleShipment();

        if (terminalStatus == ShipmentStatus.Closed)
        {
            shipment.ChangeStatus(ShipmentStatus.Booked, "EMP-101", null, Now.AddHours(1));
            shipment.ChangeStatus(ShipmentStatus.InTransit, "EMP-101", null, Now.AddHours(2));
            shipment.ChangeStatus(ShipmentStatus.CustomsClearance, "EMP-101", null, Now.AddHours(3));
            shipment.ChangeStatus(ShipmentStatus.Delivered, "EMP-101", null, Now.AddHours(4));
            shipment.ChangeStatus(ShipmentStatus.Closed, "EMP-101", null, Now.AddHours(5));
        }
        else
        {
            shipment.ChangeStatus(ShipmentStatus.Cancelled, "EMP-101", "Cancelled", Now.AddHours(1));
        }

        Assert.Throws<InvalidStatusTransitionException>(() =>
            shipment.ChangeStatus(ShipmentStatus.InTransit, "EMP-101", "Reopen attempt", Now.AddHours(6)));
    }

    private static Shipment CreateSampleShipment() =>
        Shipment.Create(
            "SHP-2026-00010", "Sample Co", "Mumbai", "Singapore",
            ShipmentMode.Sea, 10000m, 7000m, "BR-MUM", "EMP-101",
            Now.AddDays(1), Now.AddDays(5), Now);
}
