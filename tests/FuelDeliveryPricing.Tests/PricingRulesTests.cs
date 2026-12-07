using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Tests;

public class PricingRulesTests
{
    [Fact]
    public void WithCustomRates_TaskExample_ChangesOnlyPrivateVatAndGasolineExcise()
    {
        PricingRules custom = PricingRules.Default.WithCustomRates(25m, 0.52m);

        // Records compare all properties, so this also proves nothing else was changed.
        PricingRules expected = PricingRules.Default with
        {
            PrivateVatRateBeforeChange = 0.25m,
            PrivateVatRateFromChange = 0.25m,
            GasolineExcisePerLitre = 0.52m,
        };
        Assert.Equal(expected, custom);
    }

    [Fact]
    public void WithCustomRates_DoesNotChangeDefaultRules()
    {
        PricingRules.Default.WithCustomRates(25m, 0.52m);

        Assert.Equal(0.21m, PricingRules.Default.PrivateVatRateBeforeChange);
        Assert.Equal(0.23m, PricingRules.Default.PrivateVatRateFromChange);
        Assert.Equal(0.47m, PricingRules.Default.GasolineExcisePerLitre);
    }

    public static TheoryData<decimal, decimal> PercentCases =>
        new()
        {
            { 0m, 0m },
            { 12.5m, 0.125m },
            { 100m, 1m },
        };

    [Theory]
    [MemberData(nameof(PercentCases))]
    public void WithCustomRates_TurnsPercentIntoRate(decimal percent, decimal expectedRate)
    {
        PricingRules custom = PricingRules.Default.WithCustomRates(percent, 0.47m);

        Assert.Equal(expectedRate, custom.PrivateVatRateBeforeChange);
        Assert.Equal(expectedRate, custom.PrivateVatRateFromChange);
    }
}
