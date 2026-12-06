namespace FuelDeliveryPricing.Domain;

// Id is "" when the record had no id (task: "leave ShipmentID empty")
public sealed record RejectedShipment(string Id, ErrorCode Code);
