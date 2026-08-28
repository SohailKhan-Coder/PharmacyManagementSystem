using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Medicines;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class MedicinesController : ControllerBase
{
    private readonly IMedicineService _medicineService;
    private readonly IValidator<PaginationQuery> _paginationValidator;

    public MedicinesController(
        IMedicineService medicineService,
        IValidator<PaginationQuery> paginationValidator)
    {
        _medicineService = medicineService;
        _paginationValidator = paginationValidator;
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineDto>> Create(
        [FromBody] CreateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var medicine = await _medicineService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = medicine.Id }, medicine);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(MedicineDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MedicineDto>> Update(
        Guid id,
        [FromBody] UpdateMedicineRequest request,
        CancellationToken cancellationToken)
    {
        var medicine = await _medicineService.UpdateAsync(id, request, cancellationToken);
        return Ok(medicine);
    }

    [HttpGet("barcode/{barcode}/pos")]
    [ProducesResponseType(typeof(MedicinePosLookupDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicinePosLookupDto>> GetPosLookupByBarcode(
        string barcode,
        CancellationToken cancellationToken)
    {
        var medicine = await _medicineService.GetPosLookupByBarcodeAsync(barcode, cancellationToken);
        return Ok(medicine);
    }

    [HttpGet("barcode/{barcode}")]
    [ProducesResponseType(typeof(MedicineDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineDetailDto>> GetByBarcode(string barcode, CancellationToken cancellationToken)
    {
        var medicine = await _medicineService.GetByBarcodeAsync(barcode, cancellationToken);
        return Ok(medicine);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MedicineDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MedicineDetailDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var medicine = await _medicineService.GetByIdAsync(id, cancellationToken);
        return Ok(medicine);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<MedicineDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<MedicineDto>>> GetAll(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        await _paginationValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _medicineService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await _medicineService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
