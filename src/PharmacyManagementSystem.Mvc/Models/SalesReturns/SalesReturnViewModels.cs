using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Application.Common.Models.SalesReturns;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.SalesReturns;

public sealed class SalesReturnListViewModel
{
    public PagedResult<SalesReturnDto> Result { get; init; } = new();

    public string? Search { get; init; }

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public bool CanCreate { get; init; }
}

public sealed class SalesReturnDetailsViewModel
{
    public SalesReturnDto Return { get; init; } = null!;
}

public sealed class CreateSalesReturnViewModel
{
    public Guid? SaleId { get; set; }

    [Display(Name = "Search Sales")]
    public string? SaleSearch { get; set; }

    public SaleDto? SelectedSale { get; set; }

    public IReadOnlyList<SaleDto> SaleCandidates { get; set; } = [];

    public IReadOnlyList<SaleReturnLineViewModel> Lines { get; set; } = [];

    [Required(ErrorMessage = "Return number is required.")]
    [StringLength(50)]
    [Display(Name = "Return Number")]
    public string ReturnNumber { get; set; } = $"SR-{DateTime.UtcNow:yyyyMMddHHmmss}";

    [Display(Name = "Return Date")]
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;

    [StringLength(500)]
    [Display(Name = "Overall Reason")]
    public string? Reason { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public decimal EstimatedRefund { get; set; }
}

public sealed class SaleReturnLineViewModel
{
    public Guid SaleItemId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int SoldQuantity { get; set; }

    public int AlreadyReturned { get; set; }

    public int MaxReturnable => SoldQuantity - AlreadyReturned;

    public decimal UnitPrice { get; set; }

    public bool Selected { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Return quantity must be at least 1.")]
    public int? ReturnQuantity { get; set; }

    public ReturnReason ReturnReason { get; set; } = ReturnReason.CustomerReturned;

    [StringLength(500)]
    public string? ItemNotes { get; set; }
}
