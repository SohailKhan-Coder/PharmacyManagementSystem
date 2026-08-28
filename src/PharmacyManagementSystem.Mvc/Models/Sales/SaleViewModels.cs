using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Sales;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Sales;

public sealed class SaleListViewModel
{
    public PagedResult<SaleDto> Result { get; init; } = new();

    public string? Search { get; init; }

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}

public sealed class SaleDetailsViewModel
{
    public SaleDto Sale { get; init; } = null!;

    public bool CanProcessReturn { get; init; }

    public bool CanRefundPayment { get; init; }
}

public sealed class PosViewModel
{
    [Required(ErrorMessage = "Invoice number is required.")]
    [StringLength(50)]
    [Display(Name = "Invoice Number")]
    public string InvoiceNumber { get; set; } = $"POS-{DateTime.Now:yyyyMMddHHmmss}";

    [Required(ErrorMessage = "Customer is required.")]
    [Display(Name = "Customer")]
    public Guid CustomerId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Discount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal Tax { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<PosLineViewModel> Lines { get; set; } = [];

    public IReadOnlyList<SelectListItem> Customers { get; set; } = [];
}

public sealed class PosLineViewModel
{
    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public int AvailableStock { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;
}

public sealed class PosBarcodeLookupRequest
{
    public string Barcode { get; set; } = string.Empty;
}

public sealed class PosBarcodeLookupResponse
{
    public bool Success { get; set; }

    public string? Error { get; set; }

    public Guid MedicineId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string Barcode { get; set; } = string.Empty;

    public int AvailableStock { get; set; }
}
