using System.Globalization;

namespace FuelDeliveryPricing.Parsing;

public static class DateParser
{
    // The only two formats the task allows: 2024-01-15 and 15/01/2024.
    private static readonly string[] Formats = ["yyyy-MM-dd", "dd/MM/yyyy"];

    public static bool TryParse(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(
            text,
            Formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out date
        );
}
