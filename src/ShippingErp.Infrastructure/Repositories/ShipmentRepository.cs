using Microsoft.EntityFrameworkCore;
using ShippingErp.Application.Common;
using ShippingErp.Application.DTOs;
using ShippingErp.Application.Interfaces;
using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Enums;
using ShippingErp.Infrastructure.Persistence;

namespace ShippingErp.Infrastructure.Repositories;

public sealed class ShipmentRepository : IShipmentRepository
{
    private readonly ShippingErpDbContext _dbContext;

    public ShipmentRepository(ShippingErpDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Shipment?> GetByIdAsync(
        Guid id,
        bool includeHistory,
        bool asNoTracking,
        CancellationToken cancellationToken)
    {
        IQueryable<Shipment> query = _dbContext.Shipments;

        if (asNoTracking)
            query = query.AsNoTracking();

        if (includeHistory)
            query = query.Include(s => s.StatusHistory);

        return await query.FirstOrDefaultAsync(s => s.Id == id, cancellationToken);
    }

    public Task<bool> ExistsByShipmentNumberAsync(string shipmentNumber, CancellationToken cancellationToken)
    {
        var normalized = shipmentNumber.Trim().ToUpperInvariant();
        return _dbContext.Shipments
            .AsNoTracking()
            .AnyAsync(s => s.ShipmentNumber == normalized, cancellationToken);
    }

    public async Task<PagedResult<Shipment>> SearchAsync(
        ShipmentFilterRequest filter,
        CancellationToken cancellationToken)
    {
        IQueryable<Shipment> query = _dbContext.Shipments.AsNoTracking();

        // All filtering happens at the SQL query level (IQueryable)
        if (!string.IsNullOrWhiteSpace(filter.ShipmentNumber))
        {
            var shipmentNumber = filter.ShipmentNumber.Trim().ToUpperInvariant();
            query = query.Where(s => s.ShipmentNumber.Contains(shipmentNumber));
        }

        if (!string.IsNullOrWhiteSpace(filter.CustomerName))
        {
            var customer = filter.CustomerName.Trim();
            query = query.Where(s => s.CustomerName.Contains(customer));
        }

        if (!string.IsNullOrWhiteSpace(filter.Origin))
        {
            var origin = filter.Origin.Trim();
            query = query.Where(s => s.Origin.Contains(origin));
        }

        if (!string.IsNullOrWhiteSpace(filter.Destination))
        {
            var destination = filter.Destination.Trim();
            query = query.Where(s => s.Destination.Contains(destination));
        }

        if (filter.Mode.HasValue)
            query = query.Where(s => s.Mode == filter.Mode.Value);

        if (filter.Status.HasValue)
            query = query.Where(s => s.Status == filter.Status.Value);

        if (!string.IsNullOrWhiteSpace(filter.BranchId))
        {
            var branchId = filter.BranchId.Trim();
            query = query.Where(s => s.BranchId == branchId);
        }

        if (!string.IsNullOrWhiteSpace(filter.AssignedEmployeeId))
        {
            var employeeId = filter.AssignedEmployeeId.Trim();
            query = query.Where(s => s.AssignedEmployeeId == employeeId);
        }

        if (filter.DepartureFrom.HasValue)
        {
            var fromUtc = filter.DepartureFrom.Value.ToUniversalTime();
            query = query.Where(s => s.ExpectedDepartureDate >= fromUtc);
        }

        if (filter.DepartureTo.HasValue)
        {
            var toUtc = filter.DepartureTo.Value.ToUniversalTime();
            query = query.Where(s => s.ExpectedDepartureDate <= toUtc);
        }

        if (filter.ArrivalFrom.HasValue)
        {
            var fromUtc = filter.ArrivalFrom.Value.ToUniversalTime();
            query = query.Where(s => s.ExpectedArrivalDate >= fromUtc);
        }

        if (filter.ArrivalTo.HasValue)
        {
            var toUtc = filter.ArrivalTo.Value.ToUniversalTime();
            query = query.Where(s => s.ExpectedArrivalDate <= toUtc);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        query = ApplySorting(query, filter.SortBy, filter.SortDirection);

        var items = await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Shipment>(items, filter.Page, filter.PageSize, totalCount);
    }

    public async Task<ManagementSummaryResponse> GetSummaryAsync(
        DateTimeOffset asOfUtc,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Shipments.AsNoTracking();
        var utcNow = asOfUtc.ToUniversalTime();

        var totalShipments = await query.CountAsync(cancellationToken);

        var statusCounts = await query
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var shipmentsByStatus = Enum.GetValues<ShipmentStatus>()
            .ToDictionary(
                status => status.ToString(),
                status => statusCounts.FirstOrDefault(x => x.Status == status)?.Count ?? 0);

        decimal totalRevenue = 0m;
        decimal totalCost = 0m;

        if (totalShipments > 0)
        {
            // Aggregate in database without loading all rows into memory
            var totals = await query
                .GroupBy(_ => 1)
                .Select(g => new
                {
                    Revenue = g.Sum(s => s.EstimatedRevenue),
                    Cost = g.Sum(s => s.EstimatedCost)
                })
                .FirstAsync(cancellationToken);

            totalRevenue = totals.Revenue;
            totalCost = totals.Cost;
        }

        var delayedCount = await query.CountAsync(
            s => s.ExpectedArrivalDate < utcNow &&
                 s.Status != ShipmentStatus.Delivered &&
                 s.Status != ShipmentStatus.Closed &&
                 s.Status != ShipmentStatus.Cancelled,
            cancellationToken);

        return new ManagementSummaryResponse(
            TotalShipments: totalShipments,
            ShipmentsByStatus: shipmentsByStatus,
            TotalEstimatedRevenue: totalRevenue,
            TotalEstimatedCost: totalCost,
            TotalEstimatedProfit: totalRevenue - totalCost,
            DelayedShipmentCount: delayedCount,
            AsOfUtc: utcNow);
    }

    public async Task AddAsync(Shipment shipment, CancellationToken cancellationToken) =>
        await _dbContext.Shipments.AddAsync(shipment, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private static IQueryable<Shipment> ApplySorting(
        IQueryable<Shipment> query,
        string? sortBy,
        string? sortDirection)
    {
        var isDescending = string.Equals(sortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        return sortBy?.Trim().ToLowerInvariant() switch
        {
            "shipmentnumber" => isDescending
                ? query.OrderByDescending(s => s.ShipmentNumber)
                : query.OrderBy(s => s.ShipmentNumber),
            "customername" => isDescending
                ? query.OrderByDescending(s => s.CustomerName)
                : query.OrderBy(s => s.CustomerName),
            "status" => isDescending
                ? query.OrderByDescending(s => s.Status)
                : query.OrderBy(s => s.Status),
            "mode" => isDescending
                ? query.OrderByDescending(s => s.Mode)
                : query.OrderBy(s => s.Mode),
            "expecteddeparturedate" => isDescending
                ? query.OrderByDescending(s => s.ExpectedDepartureDate)
                : query.OrderBy(s => s.ExpectedDepartureDate),
            "expectedarrivaldate" => isDescending
                ? query.OrderByDescending(s => s.ExpectedArrivalDate)
                : query.OrderBy(s => s.ExpectedArrivalDate),
            "estimatedrevenue" => isDescending
                ? query.OrderByDescending(s => s.EstimatedRevenue)
                : query.OrderBy(s => s.EstimatedRevenue),
            "estimatedcost" => isDescending
                ? query.OrderByDescending(s => s.EstimatedCost)
                : query.OrderBy(s => s.EstimatedCost),
            _ => isDescending
                ? query.OrderByDescending(s => s.CreatedAt)
                : query.OrderBy(s => s.CreatedAt)
        };
    }
}
