using Microsoft.AspNetCore.Mvc;
using ShippingErp.Application.Common;
using ShippingErp.Application.DTOs;
using ShippingErp.Application.Interfaces;

namespace ShippingErp.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class ShipmentsController : ControllerBase
{
    private readonly IShipmentService _shipmentService;

    public ShipmentsController(IShipmentService shipmentService)
    {
        _shipmentService = shipmentService;
    }

    /// <summary>
    /// Creates a new shipment in Draft status.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ShipmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShipmentResponse>> Create(
        [FromBody] CreateShipmentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await _shipmentService.CreateShipmentAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Retrieves a single shipment by ID, including calculated EstimatedProfit and status history.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ShipmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShipmentResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var shipment = await _shipmentService.GetShipmentByIdAsync(id, cancellationToken);
        return Ok(shipment);
    }

    /// <summary>
    /// Searches shipments with database-level filtering, sorting, and pagination.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ShipmentListItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<ShipmentListItemResponse>>> Search(
        [FromQuery] ShipmentFilterRequest filter,
        CancellationToken cancellationToken)
    {
        var result = await _shipmentService.SearchShipmentsAsync(filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Transitions a shipment to a new status and records the change in status history.
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(ShipmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShipmentResponse>> UpdateStatus(
        Guid id,
        [FromBody] UpdateShipmentStatusRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await _shipmentService.UpdateShipmentStatusAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// Returns management summary metrics across all shipments.
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ManagementSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ManagementSummaryResponse>> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _shipmentService.GetManagementSummaryAsync(cancellationToken);
        return Ok(summary);
    }
}
