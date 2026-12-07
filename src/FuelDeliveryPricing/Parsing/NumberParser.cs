using System.Globalization;

namespace FuelDeliveryPricing.Parsing;

public static class NumberParser
{
    // Only digits, one optional sign and one optional dot. No thousands separators ("1,000"),
    // no exponent ("1e2") and no spaces: anything else is "not a number".
    private const NumberStyles AllowedStyles =
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    // True for numbers that are 0 or more, like "25" or "0.52".
    // False for text that is not a number, for "0,52" (a comma is not a decimal separator here)
    // and for negative numbers.
    public static bool TryParseNonNegative(string? text, out decimal value) =>
        decimal.TryParse(text, AllowedStyles, CultureInfo.InvariantCulture, out value) && value >= 0;
}
