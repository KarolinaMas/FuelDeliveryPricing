namespace FuelDeliveryPricing.Calculation;

public static class Money
{
    // Half-up rounding to 2 decimals, as the task requires (0.125 -> 0.13)
    public static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
