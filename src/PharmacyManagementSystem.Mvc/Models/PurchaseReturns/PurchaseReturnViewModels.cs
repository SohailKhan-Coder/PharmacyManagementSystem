using System.ComponentModel.DataAnnotations;
using PharmacyManagementSystem.Application.Common.Models;
using PharmacyManagementSystem.Application.Common.Models.PurchaseReturns;
using PharmacyManagementSystem.Application.Common.Models.Purchases;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.PurchaseReturns;

public sealed class PurchaseReturnListViewModel
{
    public PagedResult<PurchaseReturnDto> Result { get; init; } = new();

    public string? Search { get; init; }

    public DateOnly? DateFrom { get; init; }

    public DateOnly? DateTo { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public bool CanCreate { get; init; }
}

public sealed class PurchaseReturnDetailsViewModel
{
    public PurchaseReturnDto Return { get; init; } = null!;
}

public sealed class CreatePurchaseReturnViewModel
{
    public Guid? PurchaseId { get; set; }

    [Display(Name = "Search Purchases")]
    public string? PurchaseSearch { get; set; }

    public PurchaseDto? SelectedPurchase { get; set; }

    public IReadOnlyList<PurchaseDto> PurchaseCandidates { get; set; } = [];

    public IReadOnlyList<PurchaseReturnLineViewModel> Lines { get; set; } = [];

    [Required(ErrorMessage = "Return number is required.")]
    [StringLength(50)]
    [Display(Name = "Return Number")]
    public string ReturnNumber { get; set; } = $"PR-{DateTime.UtcNow:yyyyMMddHHmmss}";

    [Display(Name = "Return Date")]
    public DateOnly ReturnDate { get; set; } = DateOnly.FromDateTime(DateTime.UtcNow);

    [StringLength(500)]
    [Display(Name = "Overall Reason")]
    public string? Reason { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public decimal EstimatedTotal { get; set; }
}

public sealed class PurchaseReturnLineViewModel
{
    public Guid PurchaseItemId { get; set; }

    public string MedicineName { get; set; } = string.Empty;

    public string BatchNumber { get; set; } = string.Empty;

    public DateOnly ExpiryDate { get; set; }

    public int PurchasedQuantity { get; set; }

    public int AlreadyReturned { get; set; }

    public int AvailableStock { get; set; }

    public int MaxReturnable => Math.Min(PurchasedQuantity - AlreadyReturned, AvailableStock);

    public decimal PurchasePrice { get; set; }

    public bool Selected { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Return quantity must be at least 1.")]
    public int? ReturnQuantity { get; set; }

    public ReturnReason ReturnReason { get; set; } = ReturnReason.CustomerReturned;

    [StringLength(500)]
    public string? ItemNotes { get; set; }
}
