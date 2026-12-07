using FuelDeliveryPricing.Domain;
using FuelDeliveryPricing.Output;

namespace FuelDeliveryPricing.Tests;

public class ReportRowsTests
{
    [Fact]
    public void PriceRows_MatchTask1ExampleRow()
    {
        var shipment = new Shipment("4fc31099-170f-45f8-80b4-45b3367ea45d", FuelType.Lpg, ClientType.Private,
            new DateOnly(2024, 7, 4), 12000m, 90m, 0.51m);
        var price = new PriceBreakdown(5814.00m, 162.00m, 2160.00m, 1871.28m, 4031.28m, 10007.28m);

        string[] row = Assert.Single(ReportRows.PriceRows([new PricedShipment(shipment, price)]));

        // Same as the task's example line: 4fc31099-...,5814.00,162.00,4031.28,10007.28
        Assert.Equal(["4fc31099-170f-45f8-80b4-45b3367ea45d", "5814.00", "162.00", "4031.28", "10007.28"], row);
    }

    [Fact]
    public void ErrorRows_UseTaskErrorCodesAndKeepEmptyId()
    {
        RejectedShipment[] rejected =
        [
            new("0c4e1d0a-5b7f-4c1e-9a3e-2f6d8b1a7c55", ErrorCode.InvalidDate),
            new("", ErrorCode.MissingField),
        ];

        List<string[]> rows = ReportRows.ErrorRows(rejected).ToList();

        Assert.Equal(
            [
                ["0c4e1d0a-5b7f-4c1e-9a3e-2f6d8b1a7c55", "INVALID_DATE"],
                ["", "MISSING_FIELD"],
            ],
            rows
        );
    }

    [Fact]
    public void Headers_MatchTask()
    {
        Assert.Equal("ShipmentID,NetFuelPrice,LogisticsCost,TotalTax,GrandTotal", ReportRows.PriceHeader);
        Assert.Equal("ShipmentID,ErrorCode", ReportRows.ErrorHeader);
    }
}
