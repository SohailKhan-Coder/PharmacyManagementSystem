using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/suppliers/{supplierId:guid}")]
[Authorize]
public sealed class SupplierLedgerController : ControllerBase
{
    private readonly ISupplierLedgerService _ledgerService;
    private readonly IValidator<LedgerQuery> _ledgerQueryValidator;
    private readonly IValidator<RecordSupplierPaymentRequest> _paymentValidator;

    public SupplierLedgerController(
        ISupplierLedgerService ledgerService,
        IValidator<LedgerQuery> ledgerQueryValidator,
        IValidator<RecordSupplierPaymentRequest> paymentValidator)
    {
        _ledgerService = ledgerService;
        _ledgerQueryValidator = ledgerQueryValidator;
        _paymentValidator = paymentValidator;
    }

    [HttpGet("ledger")]
    [ProducesResponseType(typeof(PagedResult<LedgerEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerEntryDto>>> GetLedger(
        Guid supplierId,
        [FromQuery] LedgerQuery query,
        CancellationToken cancellationToken)
    {
        await _ledgerQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _ledgerService.GetLedgerAsync(supplierId, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("statement")]
    [ProducesResponseType(typeof(AccountStatementDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountStatementDto>> GetStatement(
        Guid supplierId,
        [FromQuery] LedgerQuery query,
        CancellationToken cancellationToken)
    {
        await _ledgerQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _ledgerService.GetStatementAsync(supplierId, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("balance")]
    [ProducesResponseType(typeof(decimal), StatusCodes.Status200OK)]
    public async Task<ActionResult<decimal>> GetBalance(Guid supplierId, CancellationToken cancellationToken)
    {
        var balance = await _ledgerService.GetCurrentBalanceAsync(supplierId, cancellationToken);
        return Ok(balance);
    }

    [HttpPost("payments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(SupplierPaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<SupplierPaymentDto>> RecordPayment(
        Guid supplierId,
        [FromBody] RecordSupplierPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await _paymentValidator.ValidateAndThrowAsync(request, cancellationToken);
        var payment = await _ledgerService.RecordPaymentAsync(supplierId, request, cancellationToken);
        return CreatedAtAction(nameof(GetLedger), new { supplierId }, payment);
    }
}

[ApiController]
[Route("api/suppliers/outstanding")]
[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
public sealed class SupplierOutstandingController : ControllerBase
{
    private readonly ISupplierLedgerService _ledgerService;
    private readonly IValidator<PaginationQuery> _paginationValidator;

    public SupplierOutstandingController(
        ISupplierLedgerService ledgerService,
        IValidator<PaginationQuery> paginationValidator)
    {
        _ledgerService = ledgerService;
        _paginationValidator = paginationValidator;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OutstandingBalanceDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OutstandingBalanceDto>>> GetOutstanding(
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken)
    {
        await _paginationValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _ledgerService.GetOutstandingAsync(query, cancellationToken);
        return Ok(result);
    }
}
