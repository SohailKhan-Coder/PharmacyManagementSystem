using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Returns;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/purchase-returns")]
[Route("api/purchasereturns")]
[Authorize]
public sealed class PurchaseReturnsController : ControllerBase
{
    private readonly IPurchaseReturnService _purchaseReturnService;
    private readonly IValidator<ReturnListQuery> _listQueryValidator;

    public PurchaseReturnsController(
        IPurchaseReturnService purchaseReturnService,
        IValidator<ReturnListQuery> listQueryValidator)
    {
        _purchaseReturnService = purchaseReturnService;
        _listQueryValidator = listQueryValidator;
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(PurchaseReturnDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseReturnDto>> Create(
        [FromBody] CreatePurchaseReturnRequest request,
        CancellationToken cancellationToken)
    {
        var purchaseReturn = await _purchaseReturnService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = purchaseReturn.Id }, purchaseReturn);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PurchaseReturnDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseReturnDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var purchaseReturn = await _purchaseReturnService.GetByIdAsync(id, cancellationToken);
        return Ok(purchaseReturn);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PurchaseReturnDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<PurchaseReturnDto>>> GetAll(
        [FromQuery] ReturnListQuery query,
        CancellationToken cancellationToken)
    {
        await _listQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _purchaseReturnService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }
}
