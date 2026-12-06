using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Parsing;

// Valid and rejected shipments, each list in the same order as the input file.
public sealed record ShipmentReadResult(
    IReadOnlyList<Shipment> Valid,
    IReadOnlyList<RejectedShipment> Rejected
);
