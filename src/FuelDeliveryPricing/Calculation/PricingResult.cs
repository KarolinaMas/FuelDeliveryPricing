using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Calculation;

// Priced shipments, and the shipments whose price was too big to calculate.
// Both lists keep the input order.
public sealed record PricingResult(
    IReadOnlyList<PricedShipment> Priced,
    IReadOnlyList<Shipment> Failed
);
