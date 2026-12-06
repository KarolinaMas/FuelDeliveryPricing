namespace FuelDeliveryPricing.Domain;

public sealed record Shipment(
    string Id,
    FuelType Type,
    ClientType Client,
    DateOnly Date,
    decimal Volume,
    decimal Distance,
    decimal BasePrice
);
