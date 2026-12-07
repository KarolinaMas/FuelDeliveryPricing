namespace FuelDeliveryPricing.Domain;

// A valid shipment together with its calculated price.
public sealed record PricedShipment(Shipment Shipment, PriceBreakdown Price);
