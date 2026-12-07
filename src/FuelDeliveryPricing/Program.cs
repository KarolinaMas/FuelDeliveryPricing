using System.Text.Json;
using FuelDeliveryPricing.Calculation;
using FuelDeliveryPricing.Domain;
using FuelDeliveryPricing.Input;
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
PricingResult task1 = PriceCalculator.PriceAll(input.Valid, PricingRules.Default);

// A shipment whose price is too big to calculate is reported as INVALID_VALUE.
var errors = new List<RejectedShipment>(input.Rejected);
errors.AddRange(task1.Failed.Select(shipment => new RejectedShipment(shipment.Id, ErrorCode.InvalidValue)));

CsvWriter.Write(
    Path.Combine(OutputFolder, "errors.csv"),
    ReportRows.ErrorHeader,
    ReportRows.ErrorRows(errors)
);
CsvWriter.Write(
    Path.Combine(OutputFolder, "task1.csv"),
    ReportRows.PriceHeader,
    ReportRows.PriceRows(task1.Priced)
);
Console.WriteLine($"Task 1: {task1.Priced.Count} deliveries priced, {errors.Count} rejected.");

// ---- Task 2: the same deliveries with the user's VAT and gasoline excise ----
var prompter = new ConsolePrompter(Console.In, Console.Out);

decimal? customVatPercent = prompter.AskNonNegativeNumber("Enter custom VAT rate for Private clients (%):");
if (customVatPercent is null)
{
    return StopBecauseInputEnded("task2.csv");
}

decimal? customGasolineExcise = prompter.AskNonNegativeNumber("Enter custom Excise rate for Gasoline:");
if (customGasolineExcise is null)
{
    return StopBecauseInputEnded("task2.csv");
}

PricingRules task2Rules = PricingRules.Default.WithCustomRates(customVatPercent.Value, customGasolineExcise.Value);
PricingResult task2 = PriceCalculator.PriceAll(task1.Priced.Select(priced => priced.Shipment), task2Rules);

// Only possible with absurdly large custom rates. errors.csv is already written and is about
// the input data, so these deliveries are reported here and left out of task2.csv.
foreach (Shipment shipment in task2.Failed)
{
    Console.Error.WriteLine($"Warning: {shipment.Id} is left out of task2.csv: with these rates its price is too big to calculate.");
}

CsvWriter.Write(
    Path.Combine(OutputFolder, "task2.csv"),
    ReportRows.PriceHeader,
    ReportRows.PriceRows(task2.Priced)
);
Console.WriteLine($"Task 2: {task2.Priced.Count} deliveries priced with custom rates.");

return 0;

// The input ended before all answers were given (for example, a piped file was too short).
// Files written so far are kept; the rest cannot be made without the answers.
static int StopBecauseInputEnded(string fileNotWritten)
{
    Console.WriteLine(); // the question was printed without a line break
    Console.Error.WriteLine($"Input ended before all answers were given, so {fileNotWritten} was not written.");
    return 1;
}
