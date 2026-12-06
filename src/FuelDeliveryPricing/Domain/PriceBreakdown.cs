namespace FuelDeliveryPricing.Domain;

public sealed record PriceBreakdown(
    decimal NetFuelPrice,
    decimal LogisticsCost,
    decimal Excise,
    decimal Vat,
    decimal TotalTax,
    decimal GrandTotal
);
