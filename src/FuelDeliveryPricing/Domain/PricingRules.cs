namespace FuelDeliveryPricing.Domain;

public sealed record PricingRules
{
    // Net fuel price discounts (volume over the threshold)
    public decimal LargeVolumeThreshold { get; init; } = 20000m;
    public decimal LargeVolumeDiscountRate { get; init; } = 0.10m;
    public decimal MediumVolumeThreshold { get; init; } = 5000m;
    public decimal MediumVolumeDiscountRate { get; init; } = 0.05m;

    // Logistics and delivery fees
    public decimal SmallLoadThreshold { get; init; } = 1000m;
    public decimal SmallLoadFee { get; init; } = 150.00m;
    public decimal DeliveryPricePerKilometer { get; init; } = 1.80m;

    // Excise: fixed amount per litre, depends only on fuel type
    public decimal GasolineExcisePerLitre { get; init; } = 0.47m;
    public decimal DieselExcisePerLitre { get; init; } = 0.33m;
    public decimal LpgExcisePerLitre { get; init; } = 0.18m;

    // VAT: percentage of (net + logistics + excise), depends on client type and date
    public DateOnly VatChangeDate { get; init; } = new(2024, 1, 1);
    public decimal ExemptVatRate { get; init; } = 0m;
    public decimal PrivateVatRateBeforeChange { get; init; } = 0.21m;
    public decimal PrivateVatRateFromChange { get; init; } = 0.23m;

    // The official rules from the task. Task 2 makes a changed copy with WithCustomRates.
    public static PricingRules Default { get; } = new();

    // Task 2: a copy of these rules with the user's rates. The VAT is typed as a percentage
    // (25 means 25%), so it is divided by 100. It replaces the Private rate both before and
    // from the VAT change date. Every other rule stays the same.
    public PricingRules WithCustomRates(decimal privateVatPercent, decimal gasolineExcisePerLitre) =>
        this with
        {
            PrivateVatRateBeforeChange = privateVatPercent / 100m,
            PrivateVatRateFromChange = privateVatPercent / 100m,
            GasolineExcisePerLitre = gasolineExcisePerLitre,
        };
}
