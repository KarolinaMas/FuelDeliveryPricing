using System.Text.Json;
using FuelDeliveryPricing.Domain;
using FuelDeliveryPricing.Parsing;

namespace FuelDeliveryPricing.Tests;

public class ShipmentReaderTests
{
    // Builds the JSON text of one record. Each argument is a raw JSON value, so strings need
    // their quotes ("\"DIESEL\""), and numbers do not ("1000"). Pass null to leave a field out.
    private static string Record(
        string? id = "\"a1\"",
        string? type = "\"DIESEL\"",
        string? client = "\"PRIVATE\"",
        string? date = "\"2024-05-01\"",
        string? volume = "1000",
        string? distance = "10",
        string? basePrice = "1.00"
    )
    {
        (string Name, string? Value)[] fields =
        [
            ("id", id),
            ("type", type),
            ("client", client),
            ("date", date),
            ("volume", volume),
            ("distance", distance),
            ("basePrice", basePrice),
        ];

        IEnumerable<string> present = fields
            .Where(field => field.Value is not null)
            .Select(field => $"\"{field.Name}\": {field.Value}");

        return "{ " + string.Join(", ", present) + " }";
    }

    // Wraps records in a JSON array and reads them.
    private static ShipmentReadResult Read(params string[] records) =>
        ShipmentReader.Read("[" + string.Join(",", records) + "]");

    [Fact]
    public void Read_ValidRecord_CreatesShipmentWithAllFields()
    {
        const string json = """
            [
              {
                "id": "4fc31099-170f-45f8-80b4-45b3367ea45d",
                "type": "LPG",
                "client": "PRIVATE",
                "date": "2024-07-04",
                "volume": 12000,
                "distance": 90,
                "basePrice": 0.51
              }
            ]
            """;

        ShipmentReadResult result = ShipmentReader.Read(json);

        var expected = new Shipment(
            "4fc31099-170f-45f8-80b4-45b3367ea45d",
            FuelType.Lpg,
            ClientType.Private,
            new DateOnly(2024, 7, 4),
            12000m,
            90m,
            0.51m
        );
        Assert.Equal([expected], result.Valid);
        Assert.Empty(result.Rejected);
    }

    [Theory]
    [InlineData(" diesel ", "Private", FuelType.Diesel, ClientType.Private)]
    [InlineData("Gasoline", " EXEMPT", FuelType.Gasoline, ClientType.Exempt)]
    [InlineData("lpg  ", "exempt", FuelType.Lpg, ClientType.Exempt)]
    public void Read_TypeAndClient_IgnoreCaseAndSurroundingSpaces(
        string typeText,
        string clientText,
        FuelType expectedType,
        ClientType expectedClient
    )
    {
        ShipmentReadResult result = Read(
            Record(type: $"\"{typeText}\"", client: $"\"{clientText}\"")
        );

        Shipment shipment = Assert.Single(result.Valid);
        Assert.Equal(expectedType, shipment.Type);
        Assert.Equal(expectedClient, shipment.Client);
    }

    // One case per error code, like the sample file.
    public static TheoryData<string, ErrorCode> ErrorCases =>
        new()
        {
            { Record(basePrice: null), ErrorCode.MissingField },
            { Record(type: "\"KEROSENE\""), ErrorCode.UnknownType },
            { Record(client: "\"GOVERNMENT\""), ErrorCode.UnknownClient },
            { Record(date: "\"2023-02-30\""), ErrorCode.InvalidDate },
            { Record(volume: "-2000"), ErrorCode.InvalidValue },
        };

    [Theory]
    [MemberData(nameof(ErrorCases))]
    public void Read_InvalidRecord_IsRejectedWithErrorCode(string record, ErrorCode expectedCode)
    {
        ShipmentReadResult result = Read(record);

        Assert.Empty(result.Valid);
        Assert.Equal([new RejectedShipment("a1", expectedCode)], result.Rejected);
    }

    [Fact]
    public void Read_MissingId_IsRejectedWithEmptyId()
    {
        ShipmentReadResult result = Read(Record(id: null));

        Assert.Equal([new RejectedShipment("", ErrorCode.MissingField)], result.Rejected);
    }

    [Fact]
    public void Read_SecondRecordWithSameId_IsDuplicate()
    {
        ShipmentReadResult result = Read(Record(), Record());

        Assert.Single(result.Valid);
        Assert.Equal([new RejectedShipment("a1", ErrorCode.DuplicateId)], result.Rejected);
    }

    [Fact]
    public void Read_KeepsFileOrderInBothLists()
    {
        ShipmentReadResult result = Read(
            Record(id: "\"r1\""),
            Record(id: "\"r2\"", type: "\"KEROSENE\""),
            Record(id: "\"r3\""),
            Record(id: "\"r4\"", date: "\"bad\"")
        );

        Assert.Equal(["r1", "r3"], result.Valid.Select(shipment => shipment.Id));
        Assert.Equal(["r2", "r4"], result.Rejected.Select(rejection => rejection.Id));
    }

    [Theory]
    [InlineData("[ {")] // broken JSON
    [InlineData("""{ "id": "a1" }""")] // valid JSON, but not an array
    public void Read_FileThatIsNotAJsonArray_Throws(string json)
    {
        Assert.ThrowsAny<JsonException>(() => ShipmentReader.Read(json));
    }

    // ---- Unusual records ----

    // A record with several problems gets only the first one, in this order:
    // MISSING_FIELD, UNKNOWN_TYPE, UNKNOWN_CLIENT, INVALID_DATE, INVALID_VALUE.
    public static TheoryData<string, ErrorCode> PriorityCases =>
        new()
        {
            { Record(type: "\"KEROSENE\"", basePrice: null), ErrorCode.MissingField },
            { Record(type: "\"KEROSENE\"", client: "\"GOVERNMENT\""), ErrorCode.UnknownType },
            { Record(client: "\"GOVERNMENT\"", date: "\"bad\""), ErrorCode.UnknownClient },
            { Record(date: "\"2023-02-30\"", volume: "-1"), ErrorCode.InvalidDate },
        };

    [Theory]
    [MemberData(nameof(PriorityCases))]
    public void Read_RecordWithSeveralProblems_GetsFirstErrorInPriorityOrder(
        string record,
        ErrorCode expectedCode
    )
    {
        ShipmentReadResult result = Read(record);

        Assert.Equal([new RejectedShipment("a1", expectedCode)], result.Rejected);
    }

    [Fact]
    public void Read_DuplicateWithOtherProblems_IsStillDuplicate()
    {
        ShipmentReadResult result = Read(
            Record(),
            Record(type: "\"KEROSENE\""),
            Record(basePrice: null)
        );

        Assert.Equal(
            [
                new RejectedShipment("a1", ErrorCode.DuplicateId),
                new RejectedShipment("a1", ErrorCode.DuplicateId),
            ],
            result.Rejected
        );
    }

    [Fact]
    public void Read_InvalidFirstOccurrence_StillMakesLaterOnesDuplicates()
    {
        ShipmentReadResult result = Read(Record(type: "\"KEROSENE\""), Record());

        Assert.Empty(result.Valid);
        Assert.Equal(
            [
                new RejectedShipment("a1", ErrorCode.UnknownType),
                new RejectedShipment("a1", ErrorCode.DuplicateId),
            ],
            result.Rejected
        );
    }

    [Fact]
    public void Read_ThreeRecordsWithSameId_FirstIsValidOthersAreDuplicates()
    {
        ShipmentReadResult result = Read(Record(), Record(), Record());

        Assert.Single(result.Valid);
        Assert.Equal(2, result.Rejected.Count(r => r.Code == ErrorCode.DuplicateId));
    }

    [Theory]
    [InlineData("ABC", "abc")] // capital and small letters are different
    [InlineData("a1", " a1")] // ids are not trimmed
    public void Read_IdsAreComparedExactly(string firstId, string secondId)
    {
        ShipmentReadResult result = Read(
            Record(id: $"\"{firstId}\""),
            Record(id: $"\"{secondId}\"")
        );

        Assert.Equal(2, result.Valid.Count);
        Assert.Empty(result.Rejected);
    }

    [Fact]
    public void Read_TwoRecordsWithoutId_AreBothMissingFieldNotDuplicate()
    {
        ShipmentReadResult result = Read(Record(id: null), Record(id: null));

        Assert.Equal(
            [
                new RejectedShipment("", ErrorCode.MissingField),
                new RejectedShipment("", ErrorCode.MissingField),
            ],
            result.Rejected
        );
    }

    // Unusual ids and array items that are not objects.
    public static TheoryData<string, RejectedShipment> UnusualIdCases =>
        new()
        {
            { Record(id: "null"), new RejectedShipment("", ErrorCode.MissingField) },
            { Record(id: "\"\""), new RejectedShipment("", ErrorCode.MissingField) },
            { Record(id: "123"), new RejectedShipment("123", ErrorCode.InvalidValue) },
            { "5", new RejectedShipment("", ErrorCode.MissingField) },
            { "null", new RejectedShipment("", ErrorCode.MissingField) },
            { "\"text\"", new RejectedShipment("", ErrorCode.MissingField) },
        };

    [Theory]
    [MemberData(nameof(UnusualIdCases))]
    public void Read_UnusualIdOrItem_IsRejected(string item, RejectedShipment expected)
    {
        ShipmentReadResult result = Read(item);

        Assert.Equal([expected], result.Rejected);
    }

    // Values of the wrong JSON kind, and values that look almost right.
    public static TheoryData<string, ErrorCode> UnusualValueCases =>
        new()
        {
            { Record(basePrice: "null"), ErrorCode.MissingField }, // JSON null counts as missing
            { Record(type: "5"), ErrorCode.UnknownType }, // not text
            { Record(type: "\"\""), ErrorCode.UnknownType }, // empty text is present, not missing
            { Record(type: "\"GASO LINE\""), ErrorCode.UnknownType }, // only spaces AROUND are ignored
            { Record(client: "\"\""), ErrorCode.UnknownClient },
            { Record(client: "true"), ErrorCode.UnknownClient },
            { Record(date: "20240501"), ErrorCode.InvalidDate }, // a number, not text
            { Record(date: "\" 2024-05-01\""), ErrorCode.InvalidDate }, // dates are not trimmed
            { Record(volume: "\"6200\""), ErrorCode.InvalidValue }, // number given as text
            { Record(distance: "\"10\""), ErrorCode.InvalidValue },
            { Record(basePrice: "\"1.00\""), ErrorCode.InvalidValue },
            { Record(volume: "true"), ErrorCode.InvalidValue },
            { Record(volume: "[1000]"), ErrorCode.InvalidValue },
            { Record(volume: "1e30"), ErrorCode.InvalidValue }, // too big for decimal
            { Record(volume: "0"), ErrorCode.InvalidValue },
            { Record(volume: "-0.5"), ErrorCode.InvalidValue },
            { Record(distance: "-0.01"), ErrorCode.InvalidValue },
            { Record(basePrice: "-1"), ErrorCode.InvalidValue },
        };

    [Theory]
    [MemberData(nameof(UnusualValueCases))]
    public void Read_UnusualValue_IsRejectedWithErrorCode(string record, ErrorCode expectedCode)
    {
        ShipmentReadResult result = Read(record);

        Assert.Empty(result.Valid);
        Assert.Equal([new RejectedShipment("a1", expectedCode)], result.Rejected);
    }

    // Values that look unusual but are allowed.
    public static TheoryData<string> UnusualButValidCases =>
        new()
        {
            Record(distance: "0"), // only negative distance is invalid
            Record(basePrice: "0"), // only negative basePrice is invalid
            Record(volume: "0.5"), // nothing says litres are whole numbers
            Record(volume: "1e3"), // scientific notation is still a JSON number
            Record(date: "\"29/02/2024\""), // leap day
        };

    [Theory]
    [MemberData(nameof(UnusualButValidCases))]
    public void Read_UnusualButValidValue_IsAccepted(string record)
    {
        ShipmentReadResult result = Read(record);

        Assert.Single(result.Valid);
        Assert.Empty(result.Rejected);
    }

    [Fact]
    public void Read_ExtraFieldsAreIgnored_ButFieldNamesAreCaseSensitive()
    {
        const string json = """
            [
              { "id": "a1", "type": "DIESEL", "client": "PRIVATE", "date": "2024-05-01",
                "volume": 1000, "distance": 10, "basePrice": 1.00, "driver": "Jonas" },
              { "id": "a2", "type": "DIESEL", "client": "PRIVATE", "date": "2024-05-01",
                "Volume": 1000, "distance": 10, "basePrice": 1.00 }
            ]
            """;

        ShipmentReadResult result = ShipmentReader.Read(json);

        Assert.Equal(["a1"], result.Valid.Select(shipment => shipment.Id));
        Assert.Equal([new RejectedShipment("a2", ErrorCode.MissingField)], result.Rejected);
    }

    [Theory]
    [InlineData("[]")] // no records at all
    [InlineData("[ // a comment\n ]")]
    public void Read_EmptyArray_GivesEmptyLists(string json)
    {
        ShipmentReadResult result = ShipmentReader.Read(json);

        Assert.Empty(result.Valid);
        Assert.Empty(result.Rejected);
    }

    [Fact]
    public void Read_TrailingComma_IsAllowed()
    {
        ShipmentReadResult result = ShipmentReader.Read("[" + Record() + ",]");

        Assert.Single(result.Valid);
    }
}
