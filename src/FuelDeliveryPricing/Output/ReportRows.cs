using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Output;

// Turns results into CSV rows (lists of text fields). CsvWriter then writes them to a file.
public static class ReportRows
{
    public const string PriceHeader = "ShipmentID,NetFuelPrice,LogisticsCost,TotalTax,GrandTotal";
    public const string ErrorHeader = "ShipmentID,ErrorCode";

    // task1.csv and task2.csv: one row per priced shipment, in input order.
    public static IEnumerable<string[]> PriceRows(IEnumerable<PricedShipment> pricedShipments) =>
        pricedShipments.Select(priced =>
            new[]
            {
                priced.Shipment.Id,
                CsvWriter.FormatMoney(priced.Price.NetFuelPrice),
                CsvWriter.FormatMoney(priced.Price.LogisticsCost),
                CsvWriter.FormatMoney(priced.Price.TotalTax),
                CsvWriter.FormatMoney(priced.Price.GrandTotal),
            }
        );

    // errors.csv: one row per rejected record.
    public static IEnumerable<string[]> ErrorRows(IEnumerable<RejectedShipment> rejectedShipments) =>
        rejectedShipments.Select(rejected =>
            new[] { rejected.Id, ErrorCodeText.ToCsvText(rejected.Code) }
        );
}
