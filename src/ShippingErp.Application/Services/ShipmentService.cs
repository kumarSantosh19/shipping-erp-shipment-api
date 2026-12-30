using FluentValidation;
using Microsoft.Extensions.Logging;
using ShippingErp.Application.Common;
using ShippingErp.Application.DTOs;
using ShippingErp.Application.Interfaces;
using ShippingErp.Domain.Entities;
using ShippingErp.Domain.Exceptions;

namespace ShippingErp.Application.Services;

public sealed class ShipmentService : IShipmentService
{
    private const int MaxPageSize = 100;

    private readonly IShipmentRepository _repository;
    private readonly IShipmentNumberGenerator _numberGenerator;
    private readonly IValidator<CreateShipmentRequest> _createValidator;
    private readonly IValidator<UpdateShipmentStatusRequest> _statusValidator;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ShipmentService> _logger;

    public ShipmentService(
        IShipmentRepository repository,
        IShipmentNumberGenerator numberGenerator,
        IValidator<CreateShipmentRequest> createValidator,
        IValidator<UpdateShipmentStatusRequest> statusValidator,
        TimeProvider timeProvider,
        ILogger<ShipmentService> logger)
    {
        _repository = repository;
        _numberGenerator = numberGenerator;
        _createValidator = createValidator;
        _statusValidator = statusValidator;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<ShipmentResponse> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var shipmentNumber = string.IsNullOrWhiteSpace(request.ShipmentNumber)
            ? await _numberGenerator.GenerateAsync(cancellationToken)
            : request.ShipmentNumber.Trim().ToUpperInvariant();

        if (await _repository.ExistsByShipmentNumberAsync(shipmentNumber, cancellationToken))
        {
            _logger.LogWarning("Duplicate shipment number rejected: {ShipmentNumber}", shipmentNumber);
            throw new ConflictException($"A shipment with number '{shipmentNumber}' already exists.");
        }

        var nowUtc = _timeProvider.GetUtcNow();

        var shipment = Shipment.Create(
            shipmentNumber: shipmentNumber,
            customerName: request.CustomerName,
            origin: request.Origin,
            destination: request.Destination,
            mode: request.Mode,
            estimatedRevenue: request.EstimatedRevenue,
            estimatedCost: request.EstimatedCost,
            branchId: request.BranchId,
            assignedEmployeeId: request.AssignedEmployeeId,
            expectedDepartureDate: request.ExpectedDepartureDate,
            expectedArrivalDate: request.ExpectedArrivalDate,
            utcNow: nowUtc,
            createdByEmployeeId: request.AssignedEmployeeId);

        await _repository.AddAsync(shipment, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Created shipment {ShipmentId} ({ShipmentNumber}) for customer {CustomerName}",
            shipment.Id,
            shipment.ShipmentNumber,
            shipment.CustomerName);

        return MapToDetailResponse(shipment, nowUtc);
    }

    public async Task<ShipmentResponse> GetShipmentByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var shipment = await _repository.GetByIdAsync(
            id,
            includeHistory: true,
            asNoTracking: true,
            cancellationToken);

        if (shipment is null)
            throw new NotFoundException($"Shipment with ID '{id}' was not found.");

        return MapToDetailResponse(shipment, _timeProvider.GetUtcNow());
    }

    public async Task<PagedResult<ShipmentListItemResponse>> SearchShipmentsAsync(
        ShipmentFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var normalizedFilter = filter with
        {
            Page = filter.Page < 1 ? 1 : filter.Page,
            PageSize = filter.PageSize switch
            {
                < 1 => 20,
                > MaxPageSize => MaxPageSize,
                _ => filter.PageSize
            }
        };

        if (normalizedFilter.DepartureFrom.HasValue &&
            normalizedFilter.DepartureTo.HasValue &&
            normalizedFilter.DepartureFrom > normalizedFilter.DepartureTo)
        {
            throw new DomainException("DepartureFrom cannot be later than DepartureTo.");
        }

        if (normalizedFilter.ArrivalFrom.HasValue &&
            normalizedFilter.ArrivalTo.HasValue &&
            normalizedFilter.ArrivalFrom > normalizedFilter.ArrivalTo)
        {
            throw new DomainException("ArrivalFrom cannot be later than ArrivalTo.");
        }

        var paged = await _repository.SearchAsync(normalizedFilter, cancellationToken);
        var nowUtc = _timeProvider.GetUtcNow();

        var items = paged.Items
            .Select(s => MapToListItemResponse(s, nowUtc))
            .ToList();

        return new PagedResult<ShipmentListItemResponse>(items, paged.Page, paged.PageSize, paged.TotalCount);
    }

    public async Task<ShipmentResponse> UpdateShipmentStatusAsync(
        Guid id,
        UpdateShipmentStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _statusValidator.ValidateAndThrowAsync(request, cancellationToken);

        var shipment = await _repository.GetByIdAsync(
            id,
            includeHistory: true,
            asNoTracking: false,
            cancellationToken);

        if (shipment is null)
            throw new NotFoundException($"Shipment with ID '{id}' was not found.");

        var previousStatus = shipment.Status;
        var nowUtc = _timeProvider.GetUtcNow();

        shipment.ChangeStatus(request.NewStatus, request.ChangedByEmployeeId, request.Remarks, nowUtc);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Updated shipment {ShipmentId} ({ShipmentNumber}) status from {PreviousStatus} to {NewStatus} by {EmployeeId}",
            shipment.Id,
            shipment.ShipmentNumber,
            previousStatus,
            shipment.Status,
            request.ChangedByEmployeeId);

        return MapToDetailResponse(shipment, nowUtc);
    }

    public Task<ManagementSummaryResponse> GetManagementSummaryAsync(CancellationToken cancellationToken) =>
        _repository.GetSummaryAsync(_timeProvider.GetUtcNow(), cancellationToken);

    private static ShipmentResponse MapToDetailResponse(Shipment shipment, DateTimeOffset asOfUtc) =>
        new(
            Id: shipment.Id,
            ShipmentNumber: shipment.ShipmentNumber,
            CustomerName: shipment.CustomerName,
            Origin: shipment.Origin,
            Destination: shipment.Destination,
            Mode: shipment.Mode,
            Status: shipment.Status,
            EstimatedRevenue: shipment.EstimatedRevenue,
            EstimatedCost: shipment.EstimatedCost,
            EstimatedProfit: shipment.EstimatedProfit,
            BranchId: shipment.BranchId,
            AssignedEmployeeId: shipment.AssignedEmployeeId,
            ExpectedDepartureDate: shipment.ExpectedDepartureDate,
            ExpectedArrivalDate: shipment.ExpectedArrivalDate,
            IsDelayed: shipment.IsDelayed(asOfUtc),
            CreatedAt: shipment.CreatedAt,
            UpdatedAt: shipment.UpdatedAt,
            StatusHistory: shipment.StatusHistory
                .OrderByDescending(h => h.ChangedAt)
                .Select(h => new ShipmentStatusHistoryResponse(
                    h.Id,
                    h.PreviousStatus,
                    h.NewStatus,
                    h.ChangedAt,
                    h.ChangedByEmployeeId,
                    h.Remarks))
                .ToList());

    private static ShipmentListItemResponse MapToListItemResponse(Shipment shipment, DateTimeOffset asOfUtc) =>
        new(
            Id: shipment.Id,
            ShipmentNumber: shipment.ShipmentNumber,
            CustomerName: shipment.CustomerName,
            Origin: shipment.Origin,
            Destination: shipment.Destination,
            Mode: shipment.Mode,
            Status: shipment.Status,
            EstimatedRevenue: shipment.EstimatedRevenue,
            EstimatedCost: shipment.EstimatedCost,
            EstimatedProfit: shipment.EstimatedProfit,
            BranchId: shipment.BranchId,
            AssignedEmployeeId: shipment.AssignedEmployeeId,
            ExpectedDepartureDate: shipment.ExpectedDepartureDate,
            ExpectedArrivalDate: shipment.ExpectedArrivalDate,
            IsDelayed: shipment.IsDelayed(asOfUtc),
            CreatedAt: shipment.CreatedAt,
            UpdatedAt: shipment.UpdatedAt);
}
