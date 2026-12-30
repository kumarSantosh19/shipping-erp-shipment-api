using FluentValidation;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ShippingErp.Application.DTOs;
using ShippingErp.Application.Interfaces;
using ShippingErp.Application.Services;
using ShippingErp.Application.Validators;
using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Enums;
using ShippingErp.Domain.Exceptions;

namespace ShippingErp.Tests.Services;

public sealed class ShipmentServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 30, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IShipmentRepository> _repositoryMock = new();
    private readonly Mock<IShipmentNumberGenerator> _generatorMock = new();
    private readonly ShipmentService _sut;

    public ShipmentServiceTests()
    {
        var timeProvider = new FixedTimeProvider(FixedNow);
        _sut = new ShipmentService(
            _repositoryMock.Object,
            _generatorMock.Object,
            new CreateShipmentRequestValidator(),
            new UpdateShipmentStatusRequestValidator(),
            timeProvider,
            NullLogger<ShipmentService>.Instance);
    }

    [Fact]
    public async Task CreateShipmentAsync_ValidRequest_CreatesAndReturnsResponse()
    {
        _generatorMock.Setup(g => g.GenerateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync("SHP-2026-00001");
        _repositoryMock.Setup(r => r.ExistsByShipmentNumberAsync("SHP-2026-00001", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var request = new CreateShipmentRequest(
            ShipmentNumber: null,
            CustomerName: "Global Trade Ltd",
            Origin: "Mumbai",
            Destination: "Rotterdam",
            Mode: ShipmentMode.Sea,
            EstimatedRevenue: 20000m,
            EstimatedCost: 14000m,
            BranchId: "BR-MUM",
            AssignedEmployeeId: "EMP-101",
            ExpectedDepartureDate: FixedNow.AddDays(2),
            ExpectedArrivalDate: FixedNow.AddDays(10));

        var result = await _sut.CreateShipmentAsync(request, CancellationToken.None);

        Assert.Equal("SHP-2026-00001", result.ShipmentNumber);
        Assert.Equal(ShipmentStatus.Draft, result.Status);
        Assert.Equal(6000m, result.EstimatedProfit);
        Assert.Single(result.StatusHistory);
        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Shipment>(), It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateShipmentAsync_DuplicateNumber_ThrowsConflictException()
    {
        _repositoryMock.Setup(r => r.ExistsByShipmentNumberAsync("SHP-2026-00099", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var request = new CreateShipmentRequest(
            ShipmentNumber: "SHP-2026-00099",
            CustomerName: "Global Trade Ltd",
            Origin: "Mumbai",
            Destination: "Rotterdam",
            Mode: ShipmentMode.Sea,
            EstimatedRevenue: 10000m,
            EstimatedCost: 7000m,
            BranchId: "BR-MUM",
            AssignedEmployeeId: "EMP-101",
            ExpectedDepartureDate: FixedNow.AddDays(1),
            ExpectedArrivalDate: FixedNow.AddDays(5));

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.CreateShipmentAsync(request, CancellationToken.None));

        _repositoryMock.Verify(r => r.AddAsync(It.IsAny<Shipment>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateShipmentAsync_InvalidDates_ThrowsValidationException()
    {
        var request = new CreateShipmentRequest(
            ShipmentNumber: "SHP-2026-00100",
            CustomerName: "Global Trade Ltd",
            Origin: "Delhi",
            Destination: "Frankfurt",
            Mode: ShipmentMode.Air,
            EstimatedRevenue: 9000m,
            EstimatedCost: 6000m,
            BranchId: "BR-DEL",
            AssignedEmployeeId: "EMP-102",
            ExpectedDepartureDate: FixedNow.AddDays(5),
            ExpectedArrivalDate: FixedNow.AddDays(4));

        await Assert.ThrowsAsync<ValidationException>(() =>
            _sut.CreateShipmentAsync(request, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateShipmentStatusAsync_NotFound_ThrowsNotFoundException()
    {
        _repositoryMock.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), true, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Shipment?)null);

        var request = new UpdateShipmentStatusRequest(ShipmentStatus.Booked, "EMP-101", "Confirm");

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _sut.UpdateShipmentStatusAsync(Guid.NewGuid(), request, CancellationToken.None));
    }

    private sealed class FixedTimeProvider(DateTimeOffset fixedUtcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => fixedUtcNow;
    }
}
