using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/medicines/{medicineId:guid}/batches")]
[Authorize]
public sealed class MedicineBatchesController : ControllerBase
{
    private readonly IMedicineBatchService _batchService;

    public MedicineBatchesController(IMedicineBatchService batchService)
    {
        _batchService = batchService;
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(MedicineBatchDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineBatchDto>> Create(
        Guid medicineId,
        [FromBody] CreateMedicineBatchRequest request,
        CancellationToken cancellationToken)
    {
        var batch = await _batchService.CreateAsync(medicineId, request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { medicineId, batchId = batch.Id }, batch);
    }

    [HttpPut("{batchId:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(MedicineBatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineBatchDto>> Update(
        Guid medicineId,
        Guid batchId,
        [FromBody] UpdateMedicineBatchRequest request,
        CancellationToken cancellationToken)
    {
        var batch = await _batchService.UpdateAsync(medicineId, batchId, request, cancellationToken);
        return Ok(batch);
    }

    [HttpGet("{batchId:guid}")]
    [ProducesResponseType(typeof(MedicineBatchDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineBatchDto>> GetById(
        Guid medicineId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        var batch = await _batchService.GetByIdAsync(medicineId, batchId, cancellationToken);
        return Ok(batch);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MedicineBatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MedicineBatchDto>>> GetAll(
        Guid medicineId,
        CancellationToken cancellationToken)
    {
        var batches = await _batchService.GetByMedicineIdAsync(medicineId, cancellationToken);
        return Ok(batches);
    }

    [HttpDelete("{batchId:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid medicineId,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        await _batchService.DeleteAsync(medicineId, batchId, cancellationToken);
        return NoContent();
    }
}
