using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;
    private readonly IValidator<PaginationQuery> _paginationValidator;
    private readonly IValidator<SaleListQuery> _saleListQueryValidator;
    private readonly IValidator<SalePreviewRequest> _salePreviewValidator;
    private readonly IValidator<CreateSaleRequest> _createSaleValidator;
    private readonly IValidator<RefundPaymentRequest> _refundPaymentValidator;

    public SalesController(
        ISaleService saleService,
        IValidator<PaginationQuery> paginationValidator,
        IValidator<SaleListQuery> saleListQueryValidator,
        IValidator<SalePreviewRequest> salePreviewValidator,
        IValidator<CreateSaleRequest> createSaleValidator,
        IValidator<RefundPaymentRequest> refundPaymentValidator)
    {
        _saleService = saleService;
        _paginationValidator = paginationValidator;
        _saleListQueryValidator = saleListQueryValidator;
        _salePreviewValidator = salePreviewValidator;
        _createSaleValidator = createSaleValidator;
        _refundPaymentValidator = refundPaymentValidator;
    }

    [HttpPost("preview-total")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist},{Roles.Cashier}")]
    [ProducesResponseType(typeof(SalePreviewDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SalePreviewDto>> PreviewTotal(
        [FromBody] SalePreviewRequest request,
        CancellationToken cancellationToken)
    {
        await _salePreviewValidator.ValidateAndThrowAsync(request, cancellationToken);
        var preview = await _saleService.PreviewTotalAsync(request, cancellationToken);
        return Ok(preview);
    }

    [HttpPost]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist},{Roles.Cashier}")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SaleDto>> Create(
        [FromBody] CreateSaleRequest request,
        CancellationToken cancellationToken)
    {
        await _createSaleValidator.ValidateAndThrowAsync(request, cancellationToken);
        var sale = await _saleService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = sale.Id }, sale);
    }

    [HttpPost("{id:guid}/payments/refund")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin}")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SaleDto>> RefundPayment(
        Guid id,
        [FromBody] RefundPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await _refundPaymentValidator.ValidateAndThrowAsync(request, cancellationToken);
        var sale = await _saleService.RefundPaymentAsync(id, request, cancellationToken);
        return Ok(sale);
    }

    [HttpGet("today")]
    [ProducesResponseType(typeof(PagedResult<SaleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<SaleDto>>> GetTodaySales(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        await _paginationValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _saleService.GetTodaySalesAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<SaleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<SaleDto>>> GetAll(
        [FromQuery] SaleListQuery query,
        CancellationToken cancellationToken)
    {
        await _saleListQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _saleService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var sale = await _saleService.GetByIdAsync(id, cancellationToken);
        return Ok(sale);
    }

    [HttpGet("{id:guid}/invoice")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var sale = await _saleService.GetInvoiceAsync(id, cancellationToken);
        return Ok(sale);
    }
}
