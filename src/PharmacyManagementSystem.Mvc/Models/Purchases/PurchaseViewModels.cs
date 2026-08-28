using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Purchases;

public sealed class PurchaseListViewModel
{
    public PagedResult<PurchaseDto> Result { get; init; } = new();

    public string? Search { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}

public sealed class PurchaseDetailsViewModel
{
    public PurchaseDto Purchase { get; init; } = null!;

    public bool CanManage { get; init; }
}

public sealed class PurchaseFormViewModel
{
    [Required(ErrorMessage = "Invoice number is required.")]
    [StringLength(50)]
    [Display(Name = "Invoice Number")]
    public string InvoiceNumber { get; set; } = $"PUR-{DateTime.Now:yyyyMMddHHmmss}";

    [Required(ErrorMessage = "Supplier is required.")]
    [Display(Name = "Supplier")]
    public Guid SupplierId { get; set; }

    [Required]
    [Display(Name = "Purchase Date")]
    [DataType(DataType.Date)]
    public DateOnly PurchaseDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Range(0, double.MaxValue)]
    [Display(Name = "Discount")]
    public decimal Discount { get; set; }

    [Display(Name = "Payment Status")]
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Paid;

    [StringLength(500)]
    public string? Notes { get; set; }

    public List<PurchaseLineFormViewModel> Lines { get; set; } =
    [
        new(),
        new(),
        new()
    ];

    public IReadOnlyList<SelectListItem> Suppliers { get; set; } = [];

    public IReadOnlyList<SelectListItem> Medicines { get; set; } = [];

    public CreatePurchaseRequest ToRequest()
    {
        var items = Lines
            .Where(line => line.MedicineId.HasValue && line.Quantity > 0 && line.ExpiryDate.HasValue)
            .Select(line => new CreatePurchaseItemRequest
            {
                MedicineId = line.MedicineId!.Value,
                BatchNumber = line.BatchNumber.Trim(),
                ExpiryDate = line.ExpiryDate!.Value,
                Quantity = line.Quantity,
                PurchasePrice = line.PurchasePrice,
                SalePrice = line.SalePrice
            })
            .ToList();

        return new CreatePurchaseRequest
        {
            InvoiceNumber = InvoiceNumber.Trim(),
            SupplierId = SupplierId,
            PurchaseDate = PurchaseDate,
            Discount = Discount,
            PaymentStatus = PaymentStatus,
            Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            Items = items
        };
    }
}

public sealed class PurchaseLineFormViewModel
{
    [Display(Name = "Medicine")]
    public Guid? MedicineId { get; set; }

    [StringLength(50)]
    [Display(Name = "Batch Number")]
    public string BatchNumber { get; set; } = string.Empty;

    [Display(Name = "Expiry Date")]
    [DataType(DataType.Date)]
    public DateOnly? ExpiryDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(1));

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0.01, double.MaxValue, ErrorMessage = "Purchase price must be greater than zero.")]
    [Display(Name = "Purchase Price")]
    public decimal PurchasePrice { get; set; } = 10m;

    [Range(0.01, double.MaxValue, ErrorMessage = "Sale price must be greater than zero.")]
    [Display(Name = "Sale Price")]
    public decimal SalePrice { get; set; } = 15m;
}

public sealed class UpdatePurchasePaymentViewModel
{
    public Guid PurchaseId { get; set; }

    public PaymentStatus PaymentStatus { get; set; }
}
