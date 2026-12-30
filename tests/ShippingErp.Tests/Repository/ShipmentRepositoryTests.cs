using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShippingErp.Application.DTOs;
using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Enums;
using ShippingErp.Infrastructure.Persistence;
using ShippingErp.Infrastructure.Repositories;

namespace ShippingErp.Tests.Repository;

public sealed class ShipmentRepositoryTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TestSqliteDbContext _dbContext;
    private readonly ShipmentRepository _repository;

    public ShipmentRepositoryTests()
    {
        _connection = new SqliteConnection("Filename=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ShippingErpDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new TestSqliteDbContext(options);
        _dbContext.Database.EnsureCreated();
        _repository = new ShipmentRepository(_dbContext);
    }

    [Fact]
    public async Task GetSummaryAsync_CalculatesTotalsAndDelayedCountAccurately()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

        // 1. Delayed active shipment (arrival in past, InTransit)
        var delayedActive = Shipment.Create(
            "SHP-1", "Alpha", "Mumbai", "Dubai", ShipmentMode.Sea,
            10000m, 6000m, "BR-1", "EMP-1",
            now.AddDays(-10), now.AddDays(-2), now.AddDays(-12));
        delayedActive.ChangeStatus(ShipmentStatus.Booked, "EMP-1", null, now.AddDays(-11));
        delayedActive.ChangeStatus(ShipmentStatus.InTransit, "EMP-1", null, now.AddDays(-10));

        // 2. On-time active shipment (arrival in future, Draft)
        var onTimeDraft = Shipment.Create(
            "SHP-2", "Beta", "Delhi", "London", ShipmentMode.Air,
            8000m, 5000m, "BR-2", "EMP-2",
            now.AddDays(1), now.AddDays(4), now);

        // 3. Past arrival BUT Delivered (must NOT count as delayed)
        var deliveredPast = Shipment.Create(
            "SHP-3", "Gamma", "Chennai", "Singapore", ShipmentMode.Sea,
            12000m, 9000m, "BR-1", "EMP-3",
            now.AddDays(-15), now.AddDays(-5), now.AddDays(-16));
        deliveredPast.ChangeStatus(ShipmentStatus.Booked, "EMP-3", null, now.AddDays(-15));
        deliveredPast.ChangeStatus(ShipmentStatus.InTransit, "EMP-3", null, now.AddDays(-14));
        deliveredPast.ChangeStatus(ShipmentStatus.CustomsClearance, "EMP-3", null, now.AddDays(-7));
        deliveredPast.ChangeStatus(ShipmentStatus.Delivered, "EMP-3", null, now.AddDays(-5));

        // 4. Past arrival BUT Cancelled (must NOT count as delayed)
        var cancelledPast = Shipment.Create(
            "SHP-4", "Delta", "Pune", "Goa", ShipmentMode.Road,
            3000m, 2000m, "BR-2", "EMP-4",
            now.AddDays(-8), now.AddDays(-1), now.AddDays(-9));
        cancelledPast.ChangeStatus(ShipmentStatus.Cancelled, "EMP-4", "Cancelled", now.AddDays(-8));

        await _dbContext.Shipments.AddRangeAsync(delayedActive, onTimeDraft, deliveredPast, cancelledPast);
        await _dbContext.SaveChangesAsync();

        var summary = await _repository.GetSummaryAsync(now, CancellationToken.None);

        Assert.Equal(4, summary.TotalShipments);
        Assert.Equal(33000m, summary.TotalEstimatedRevenue);
        Assert.Equal(22000m, summary.TotalEstimatedCost);
        Assert.Equal(11000m, summary.TotalEstimatedProfit);
        Assert.Equal(1, summary.DelayedShipmentCount);
        Assert.Equal(1, summary.ShipmentsByStatus[nameof(ShipmentStatus.InTransit)]);
        Assert.Equal(1, summary.ShipmentsByStatus[nameof(ShipmentStatus.Draft)]);
        Assert.Equal(1, summary.ShipmentsByStatus[nameof(ShipmentStatus.Delivered)]);
        Assert.Equal(1, summary.ShipmentsByStatus[nameof(ShipmentStatus.Cancelled)]);
        Assert.Equal(0, summary.ShipmentsByStatus[nameof(ShipmentStatus.Closed)]);
    }

    [Fact]
    public async Task SearchAsync_FiltersAndPaginatesAtDatabaseLevel()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

        for (var i = 1; i <= 5; i++)
        {
            var shipment = Shipment.Create(
                $"SHP-SEA-{i:D2}", $"Customer {i}", "Mumbai", "Rotterdam", ShipmentMode.Sea,
                5000m * i, 3000m * i, "BR-MUM", "EMP-1",
                now.AddDays(i), now.AddDays(i + 5), now.AddMinutes(i));
            await _dbContext.Shipments.AddAsync(shipment);
        }

        var airShipment = Shipment.Create(
            "SHP-AIR-01", "Air Customer", "Delhi", "Frankfurt", ShipmentMode.Air,
            9000m, 6000m, "BR-DEL", "EMP-2",
            now.AddDays(2), now.AddDays(4), now);
        await _dbContext.Shipments.AddAsync(airShipment);
        await _dbContext.SaveChangesAsync();

        var filter = new ShipmentFilterRequest(
            Mode: ShipmentMode.Sea,
            BranchId: "BR-MUM",
            SortBy: "shipmentNumber",
            SortDirection: "asc",
            Page: 2,
            PageSize: 2);

        var result = await _repository.SearchAsync(filter, CancellationToken.None);

        Assert.Equal(5, result.TotalCount);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal("SHP-SEA-03", result.Items[0].ShipmentNumber);
        Assert.Equal("SHP-SEA-04", result.Items[1].ShipmentNumber);
    }

    [Fact]
    public async Task UpdateStatus_OnTrackedShipment_InsertsNewHistoryRowWithoutConcurrencyError()
    {
        var now = new DateTimeOffset(2026, 12, 30, 12, 0, 0, TimeSpan.Zero);

        var shipment = Shipment.Create(
            "SHP-HIST-01", "History Test Co", "Mumbai", "Dubai", ShipmentMode.Sea,
            10000m, 6000m, "BR-MUM", "EMP-1",
            now.AddDays(1), now.AddDays(5), now);

        await _repository.AddAsync(shipment, CancellationToken.None);
        await _repository.SaveChangesAsync(CancellationToken.None);
        _dbContext.ChangeTracker.Clear();

        var tracked = await _repository.GetByIdAsync(
            shipment.Id,
            includeHistory: true,
            asNoTracking: false,
            CancellationToken.None);

        Assert.NotNull(tracked);
        tracked!.ChangeStatus(ShipmentStatus.Booked, "EMP-2", "Carrier confirmed", now.AddMinutes(30));
        await _repository.SaveChangesAsync(CancellationToken.None);

        _dbContext.ChangeTracker.Clear();
        var reloaded = await _repository.GetByIdAsync(
            shipment.Id,
            includeHistory: true,
            asNoTracking: true,
            CancellationToken.None);

        Assert.NotNull(reloaded);
        Assert.Equal(ShipmentStatus.Booked, reloaded!.Status);
        Assert.Equal(2, reloaded.StatusHistory.Count);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }

    /// <summary>
    /// Adapts SQL Server-specific RowVersion and DateTimeOffset storage for fast in-memory SQLite tests.
    /// Production code uses SQL Server directly via ShippingErpDbContext.
    /// </summary>
    private sealed class TestSqliteDbContext : ShippingErpDbContext
    {
        public TestSqliteDbContext(DbContextOptions<ShippingErpDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // SQLite does not auto-generate SQL Server rowversion columns.
            modelBuilder.Entity<Shipment>()
                .Property(s => s.RowVersion)
                .IsRowVersion()
                .IsRequired(false)
                .HasDefaultValue(Array.Empty<byte>());

            // Convert DateTimeOffset to UTC ticks so SQLite supports <, >=, and ORDER BY comparisons.
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset))
                    {
                        property.SetValueConverter(
                            new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTimeOffset, long>(
                                v => v.ToUniversalTime().UtcTicks,
                                v => new DateTimeOffset(v, TimeSpan.Zero)));
                    }
                    else if (property.ClrType == typeof(DateTimeOffset?))
                    {
                        property.SetValueConverter(
                            new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTimeOffset?, long?>(
                                v => v.HasValue ? v.Value.ToUniversalTime().UtcTicks : null,
                                v => v.HasValue ? new DateTimeOffset(v.Value, TimeSpan.Zero) : null));
                    }
                }
            }
        }
    }
}
