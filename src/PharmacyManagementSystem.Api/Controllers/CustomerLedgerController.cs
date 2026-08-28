using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmacyManagementSystem.Application.Common.Interfaces;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Ledger;
using PharmacyManagementSystem.Domain.Constants;

namespace PharmacyManagementSystem.Api.Controllers;

[ApiController]
[Route("api/customers/{customerId:guid}")]
[Authorize]
public sealed class CustomerLedgerController : ControllerBase
{
    private readonly ICustomerLedgerService _ledgerService;
    private readonly IValidator<LedgerQuery> _ledgerQueryValidator;
    private readonly IValidator<PaginationQuery> _paginationValidator;
    private readonly IValidator<RecordCustomerPaymentRequest> _paymentValidator;

    public CustomerLedgerController(
        ICustomerLedgerService ledgerService,
        IValidator<LedgerQuery> ledgerQueryValidator,
        IValidator<PaginationQuery> paginationValidator,
        IValidator<RecordCustomerPaymentRequest> paymentValidator)
    {
        _ledgerService = ledgerService;
        _ledgerQueryValidator = ledgerQueryValidator;
        _paginationValidator = paginationValidator;
        _paymentValidator = paymentValidator;
    }

    [HttpGet("ledger")]
    [ProducesResponseType(typeof(PagedResult<LedgerEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerEntryDto>>> GetLedger(
        Guid customerId,
        [FromQuery] LedgerQuery query,
        CancellationToken cancellationToken)
    {
        await _ledgerQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _ledgerService.GetLedgerAsync(customerId, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("statement")]
    [ProducesResponseType(typeof(AccountStatementDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountStatementDto>> GetStatement(
        Guid customerId,
        [FromQuery] LedgerQuery query,
        CancellationToken cancellationToken)
    {
        await _ledgerQueryValidator.ValidateAndThrowAsync(query, cancellationToken);
        var result = await _ledgerService.GetStatementAsync(customerId, query, cancellationToken);
        return Ok(result);
    }

    [HttpGet("balance")]
    [ProducesResponseType(typeof(decimal), StatusCodes.Status200OK)]
    public async Task<ActionResult<decimal>> GetBalance(Guid customerId, CancellationToken cancellationToken)
    {
        var balance = await _ledgerService.GetCurrentBalanceAsync(customerId, cancellationToken);
        return Ok(balance);
    }

    [HttpPost("payments")]
    [Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
    [ProducesResponseType(typeof(CustomerPaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CustomerPaymentDto>> RecordPayment(
        Guid customerId,
        [FromBody] RecordCustomerPaymentRequest request,
        CancellationToken cancellationToken)
    {
        await _paymentValidator.ValidateAndThrowAsync(request, cancellationToken);
        var payment = await _ledgerService.RecordPaymentAsync(customerId, request, cancellationToken);
        return CreatedAtAction(nameof(GetLedger), new { customerId }, payment);
    }
}

[ApiController]
[Route("api/customers/outstanding")]
[Authorize(Roles = $"{Roles.SuperAdmin},{Roles.Admin},{Roles.Pharmacist}")]
public sealed class CustomerOutstandingController : ControllerBase
{
    private readonly ICustomerLedgerService _ledgerService;
    private readonly IValidator<PaginationQuery> _paginationValidator;

    public CustomerOutstandingController(
        ICustomerLedgerService ledgerService,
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
