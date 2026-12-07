using System.Text.Json;
using FuelDeliveryPricing.Calculation;
using FuelDeliveryPricing.Domain;
using FuelDeliveryPricing.Output;
using FuelDeliveryPricing.Parsing;

// Relative paths: files are read from, and written to, the folder the program is started in.
const string ShipmentsFile = "shipments.json";
const string OutputFolder = "output";

// ---- Read and validate shipments ----
ShipmentReadResult input;
try
{
    input = ShipmentReader.Read(File.ReadAllText(ShipmentsFile));
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
{
    Console.Error.WriteLine($"Cannot read {ShipmentsFile}: {exception.Message}");
    return 1;
}

// ---- Task 1: standard prices ----
var task1 = new List<PricedShipment>();
var errors = new List<RejectedShipment>(input.Rejected);

foreach (Shipment shipment in input.Valid)
{
    if (PriceCalculator.TryCalculate(shipment, PricingRules.Default, out PriceBreakdown? price))
    {
        task1.Add(new PricedShipment(shipment, price));
    }
    else
    {
        errors.Add(new RejectedShipment(shipment.Id, ErrorCode.InvalidValue));
    }
}

CsvWriter.Write(
    Path.Combine(OutputFolder, "errors.csv"),
    ReportRows.ErrorHeader,
    ReportRows.ErrorRows(errors)
);
CsvWriter.Write(
    Path.Combine(OutputFolder, "task1.csv"),
    ReportRows.PriceHeader,
    ReportRows.PriceRows(task1)
);
Console.WriteLine($"Task 1: {task1.Count} deliveries priced, {errors.Count} rejected.");

return 0;
