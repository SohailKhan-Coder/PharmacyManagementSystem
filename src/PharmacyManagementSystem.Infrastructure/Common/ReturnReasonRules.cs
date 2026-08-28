using PharmacyManagementSystem.Application.Common.Exceptions;
using PharmacyManagementSystem.Domain.Enums;

namespace PharmacyManagementSystem.Infrastructure.Common;

internal static class ReturnReasonRules
{
    public static bool RestoresToSellableStock(ReturnReason reason) =>
        reason is ReturnReason.CustomerReturned or ReturnReason.WrongMedicine;

    public static string FormatReason(ReturnReason reason, string? notes)
    {
        var label = reason switch
        {
            ReturnReason.CustomerReturned => "Customer returned",
            ReturnReason.WrongMedicine => "Wrong medicine",
            ReturnReason.DamagedMedicine => "Damaged medicine",
            ReturnReason.ExpiredMedicine => "Expired medicine",
            ReturnReason.Other => "Other",
            _ => reason.ToString()
        };

        if (reason == ReturnReason.Other && !string.IsNullOrWhiteSpace(notes))
        {
            return $"{label}: {notes.Trim()}";
        }

        return string.IsNullOrWhiteSpace(notes) ? label : $"{label} — {notes.Trim()}";
    }

    public static void ValidateNotes(ReturnReason reason, string? notes)
    {
        if (reason == ReturnReason.Other && string.IsNullOrWhiteSpace(notes))
        {
            throw new BadRequestAppException("Notes are required when return reason is Other.");
        }
    }
}
