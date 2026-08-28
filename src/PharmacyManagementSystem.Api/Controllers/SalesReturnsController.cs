using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/sales-returns")]
[Route("api/salesreturns")]
[Authorize]
public sealed class SalesReturnsController : ControllerBase
{
    private readonly ISalesReturnService _salesReturnService;
    private readonly IValidator<ReturnListQuery> _listQueryValidator;

    public SalesReturnsController(
        ISalesReturnService salesReturnService,
        IValidator<ReturnListQuery> listQueryValidator)
    {
        _salesReturnService = salesReturnService;
        _listQueryValidator = listQueryValidator;
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist},{Roles.Cashier}")]
    [ProducesResponseType(typeof(SalesReturnDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SalesReturnDto>> Create(
        [FromBody] CreateSalesReturnRequest request,
        CancellationToken cancellationToken)
    {
        var salesReturn = await _salesReturnService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = salesReturn.Id }, salesReturn);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SalesReturnDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SalesReturnDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var salesReturn = await _salesReturnService.GetByIdAsync(id, cancellationToken);
        return Ok(salesReturn);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SalesReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<SalesReturnDto>>> GetAll(
        [FromQuery] ReturnListQuery query,
        CancellationToken cancellationToken)
    {
        await _listQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _salesReturnService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }
}
