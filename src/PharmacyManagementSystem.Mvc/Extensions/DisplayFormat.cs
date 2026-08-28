using System.Globalization;

namespace PharmacyManagementSystem.Mvc.Extensions;

public static class DisplayFormat
{
    private static readonly CultureInfo Culture = CultureInfo.CurrentCulture;

    public static string Currency(decimal value) => $"Rs {value.ToString("N2", Culture)}";

    public static string Number(decimal value, int decimals = 2) =>
        value.ToString($"N{decimals}", Culture);

    public static string Integer(int value) => value.ToString("N0", Culture);

    public static string Date(DateOnly value) => value.ToString("d", Culture);

    public static string DateTimeLocal(DateTime value) => value.ToLocalTime().ToString("g", Culture);

    public static string DateTimeFull(DateTime value) => value.ToLocalTime().ToString("F", Culture);
}
