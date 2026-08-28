using System.Text.RegularExpressions;
using PharmacyManagementSystem.Application.Common.Exceptions;

namespace PharmacyManagementSystem.Infrastructure.Common;

public static partial class BarcodeValidation
{
    public const int MaxLength = 100;

    [GeneratedRegex(@"[^\x20-\x7E]")]
    private static partial Regex InvalidBarcodeCharacters();

    public static string Normalize(string barcode) => barcode.Trim();

    public static string ValidateAndNormalize(string barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
        {
            throw new BadRequestAppException("Barcode is required.");
        }

        var normalized = Normalize(barcode);
        if (normalized.Length > MaxLength)
        {
            throw new BadRequestAppException("Invalid barcode.");
        }

        if (InvalidBarcodeCharacters().IsMatch(normalized))
        {
            throw new BadRequestAppException("Invalid barcode.");
        }

        return normalized;
    }
}
