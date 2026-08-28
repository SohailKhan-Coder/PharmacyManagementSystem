using Microsoft.AspNetCore.Mvc.Rendering;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Mvc.Models.Returns;

public static class ReturnReasonDisplay
{
    public static string Format(ReturnReason reason) => reason switch
    {
        ReturnReason.CustomerReturned => "Customer returned",
        ReturnReason.WrongMedicine => "Wrong medicine",
        ReturnReason.DamagedMedicine => "Damaged medicine",
        ReturnReason.ExpiredMedicine => "Expired medicine",
        ReturnReason.Other => "Other",
        _ => reason.ToString()
    };

    public static IReadOnlyList<SelectListItem> SelectListItems() =>
        Enum.GetValues<ReturnReason>()
            .Select(reason => new SelectListItem(Format(reason), ((int)reason).ToString()))
            .ToList();
}
