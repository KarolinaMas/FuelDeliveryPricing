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
}
