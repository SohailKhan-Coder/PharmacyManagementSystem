using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Inventory;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;
    private readonly IValidator<InventoryHistoryQuery> _historyQueryValidator;
    private readonly IValidator<PaginationQuery> _paginationValidator;

    public InventoryController(
        IInventoryService inventoryService,
        IValidator<InventoryHistoryQuery> historyQueryValidator,
        IValidator<PaginationQuery> paginationValidator)
    {
        _inventoryService = inventoryService;
        _historyQueryValidator = historyQueryValidator;
        _paginationValidator = paginationValidator;
    }

    [HttpGet("stock")]
    [ProducesResponseType(typeof(PagedResult<StockSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<StockSummaryDto>>> GetCurrentStock(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        await _paginationValidator.ValidateAndThrowAsync(query, cancellationToken);
        var stock = await _inventoryService.GetCurrentStockPagedAsync(query, cancellationToken);
        return Ok(stock);
    }

    [HttpGet("stock/medicines/{medicineId:guid}")]
    [ProducesResponseType(typeof(MedicineStockDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineStockDto>> GetStockByMedicine(
        Guid medicineId,
        CancellationToken cancellationToken)
    {
        var stock = await _inventoryService.GetStockByMedicineAsync(medicineId, cancellationToken);
        return Ok(stock);
    }

    [HttpGet("stock/batches/{batchId:guid}")]
    [ProducesResponseType(typeof(BatchStockDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BatchStockDto>> GetStockByBatch(
        Guid batchId,
        CancellationToken cancellationToken)
    {
        var stock = await _inventoryService.GetStockByBatchAsync(batchId, cancellationToken);
        return Ok(stock);
    }

    [HttpGet("low-stock")]
    [ProducesResponseType(typeof(IReadOnlyList<StockSummaryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<StockSummaryDto>>> GetLowStock(CancellationToken cancellationToken)
    {
        var stock = await _inventoryService.GetLowStockMedicinesAsync(cancellationToken);
        return Ok(stock);
    }

    [HttpGet("expiring")]
    [ProducesResponseType(typeof(IReadOnlyList<BatchStockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<BatchStockDto>>> GetExpiring(
        [FromQuery] int withinDays = 30,
        CancellationToken cancellationToken = default)
    {
        var batches = await _inventoryService.GetExpiringMedicinesAsync(withinDays, cancellationToken);
        return Ok(batches);
    }

    [HttpGet("expired")]
    [ProducesResponseType(typeof(IReadOnlyList<BatchStockDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<BatchStockDto>>> GetExpired(CancellationToken cancellationToken)
    {
        var batches = await _inventoryService.GetExpiredMedicinesAsync(cancellationToken);
        return Ok(batches);
    }

    [HttpPost("adjustments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(InventoryHistoryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InventoryHistoryDto>> AdjustStock(
        [FromBody] StockAdjustmentRequest request,
        CancellationToken cancellationToken)
    {
        var history = await _inventoryService.AdjustStockAsync(request, cancellationToken);
        return Ok(history);
    }

    [HttpGet("history")]
    [ProducesResponseType(typeof(PagedResult<InventoryHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<InventoryHistoryDto>>> GetHistory(
        [FromQuery] InventoryHistoryQuery query,
        CancellationToken cancellationToken)
    {
        await _historyQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var history = await _inventoryService.GetHistoryAsync(query, cancellationToken);
        return Ok(history);
    }
}
