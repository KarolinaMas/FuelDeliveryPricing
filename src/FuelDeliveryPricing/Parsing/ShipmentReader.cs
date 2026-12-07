using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Parsing;

public static class ShipmentReader
{
    // Every field except id. id is checked separately because it decides DUPLICATE_ID.
    private static readonly string[] RequiredFields =
    [
        "type",
        "client",
        "date",
        "volume",
        "distance",
        "basePrice",
    ];

    // A stray trailing comma or a comment should not make the whole file unreadable.
    private static readonly JsonDocumentOptions Options = new()
    {
        AllowTrailingCommas = true,
        CommentHandling = JsonCommentHandling.Skip,
    };

    // Throws JsonException if the text is not valid JSON or is not an array.
    public static ShipmentReadResult Read(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json, Options);

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("The shipments file must contain a JSON array.");
        }

        var valid = new List<Shipment>();
        var rejected = new List<RejectedShipment>();
        var seenIds = new HashSet<string>(StringComparer.Ordinal); // exact match: "ABC" != "abc"

        foreach (JsonElement record in document.RootElement.EnumerateArray())
        {
            // 1. Not an object (for example 5 or null): it has no fields at all.
            if (record.ValueKind != JsonValueKind.Object)
            {
                rejected.Add(new RejectedShipment("", ErrorCode.MissingField));
                continue;
            }

            // 2. id missing or null.
            if (
                !record.TryGetProperty("id", out JsonElement idValue)
                || idValue.ValueKind == JsonValueKind.Null
            )
            {
                rejected.Add(new RejectedShipment("", ErrorCode.MissingField));
                continue;
            }

            // 3. id is not text (for example 123): keep its raw JSON text so the row can be identified.
            if (idValue.ValueKind != JsonValueKind.String)
            {
                rejected.Add(new RejectedShipment(idValue.GetRawText(), ErrorCode.InvalidValue));
                continue;
            }

            // 4. An empty id counts as missing too. Checked after 3, because GetString only works on text.
            string id = idValue.GetString() ?? "";
            if (id.Length == 0)
            {
                rejected.Add(new RejectedShipment("", ErrorCode.MissingField));
                continue;
            }

            // 5. Add returns false if the id is already in the set. The first occurrence is
            //    registered here, before its other fields are checked, so it counts even if invalid.
            if (!seenIds.Add(id))
            {
                rejected.Add(new RejectedShipment(id, ErrorCode.DuplicateId));
                continue;
            }

            // 6-11. All other fields.
            if (TryParseRecord(record, id, out Shipment? shipment, out ErrorCode error))
            {
                valid.Add(shipment);
            }
            else
            {
                rejected.Add(new RejectedShipment(id, error));
            }
        }

        return new ShipmentReadResult(valid, rejected);
    }

    // Checks the fields in priority order and returns the first problem found.
    private static bool TryParseRecord(
        JsonElement record,
        string id,
        [NotNullWhen(true)] out Shipment? shipment,
        out ErrorCode error
    )
    {
        shipment = null;

        // 6. Any other field missing or null.
        if (RequiredFields.Any(name => IsMissing(record, name)))
        {
            error = ErrorCode.MissingField;
            return false;
        }

        // 7. Unknown fuel type.
        if (!TryReadFuelType(record.GetProperty("type"), out FuelType type))
        {
            error = ErrorCode.UnknownType;
            return false;
        }

        // 8. Unknown client type.
        if (!TryReadClientType(record.GetProperty("client"), out ClientType client))
        {
            error = ErrorCode.UnknownClient;
            return false;
        }

        // 9. Not a real date in one of the two formats.
        if (!TryReadDate(record.GetProperty("date"), out DateOnly date))
        {
            error = ErrorCode.InvalidDate;
            return false;
        }

        // 10a. Each value must be a JSON number that fits in a decimal ("6200" as text is not).
        if (
            !TryReadNumber(record.GetProperty("volume"), out decimal volume)
            || !TryReadNumber(record.GetProperty("distance"), out decimal distance)
            || !TryReadNumber(record.GetProperty("basePrice"), out decimal basePrice)
        )
        {
            error = ErrorCode.InvalidValue;
            return false;
        }

        // 10b. Allowed ranges: volume above 0; distance and basePrice 0 or more.
        if (volume <= 0 || distance < 0 || basePrice < 0)
        {
            error = ErrorCode.InvalidValue;
            return false;
        }

        // 11. Everything is valid.
        shipment = new Shipment(id, type, client, date, volume, distance, basePrice);
        error = default; // not used when the method returns true
        return true;
    }

    private static bool IsMissing(JsonElement record, string name) =>
        !record.TryGetProperty(name, out JsonElement value)
        || value.ValueKind == JsonValueKind.Null;

    // type and client ignore case and surrounding spaces.
    // A value that is not a JSON string (for example 5) gives null, so it never matches.
    private static string? NormalizeText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim().ToUpperInvariant()
            : null;

    private static bool TryReadFuelType(JsonElement value, out FuelType type)
    {
        type = default;
        switch (NormalizeText(value))
        {
            case "GASOLINE":
                type = FuelType.Gasoline;
                return true;
            case "DIESEL":
                type = FuelType.Diesel;
                return true;
            case "LPG":
                type = FuelType.Lpg;
                return true;
            default:
                return false;
        }
    }

    private static bool TryReadClientType(JsonElement value, out ClientType client)
    {
        client = default;
        switch (NormalizeText(value))
        {
            case "PRIVATE":
                client = ClientType.Private;
                return true;
            case "EXEMPT":
                client = ClientType.Exempt;
                return true;
            default:
                return false;
        }
    }

    // Dates are not trimmed. A value that is not a JSON string gives null, which DateParser rejects.
    private static bool TryReadDate(JsonElement value, out DateOnly date)
    {
        string? text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return DateParser.TryParse(text, out date);
    }

    // && stops early: TryGetDecimal is only called on a Number (on other kinds it would throw).
    // TryGetDecimal returns false if the number is too big for decimal (for example 1e30).
    private static bool TryReadNumber(JsonElement value, out decimal number)
    {
        number = 0;
        return value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out number);
    }
}
