using FuelDeliveryPricing.Calculation;
using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Tests;

public class PriceCalculatorTests
{
    // Task 2 example from the task: VAT 25% for private clients, gasoline excise 0.52.
    private static readonly PricingRules CustomRules = PricingRules.Default with
    {
        PrivateVatRateBeforeChange = 0.25m,
        PrivateVatRateFromChange = 0.25m,
        GasolineExcisePerLitre = 0.52m,
    };

    // A simple shipment for boundary tests: no discount, no small load fee, easy numbers.
    // Net 1000.00, logistics 18.00, excise 330.00. Each test changes only what it checks, using `with`.
    private static readonly Shipment BaseShipment = new(
        "test-id",
        FuelType.Diesel,
        ClientType.Private,
        new DateOnly(2024, 5, 1),
        Volume: 1000m,
        Distance: 10m,
        BasePrice: 1.00m
    );

    // ---- Full examples: all six values ----

    [Fact]
    public void Calculate_TaskExample_MatchesTask1Values()
    {
        var shipment = new Shipment("4fc31099-170f-45f8-80b4-45b3367ea45d", FuelType.Lpg, ClientType.Private,
            new DateOnly(2024, 7, 4), 12000m, 90m, 0.51m);

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(new PriceBreakdown(5814.00m, 162.00m, 2160.00m, 1871.28m, 4031.28m, 10007.28m), result);
    }

    [Fact]
    public void Calculate_TaskExample_MatchesTask2Values()
    {
        var shipment = new Shipment("4fc31099-170f-45f8-80b4-45b3367ea45d", FuelType.Lpg, ClientType.Private,
            new DateOnly(2024, 7, 4), 12000m, 90m, 0.51m);

        var result = PriceCalculator.Calculate(shipment, CustomRules);

        Assert.Equal(new PriceBreakdown(5814.00m, 162.00m, 2160.00m, 2034.00m, 4194.00m, 10170.00m), result);
    }

    [Fact]
    public void Calculate_Exactly5000LitresIn2023_NoDiscountAnd21PercentVat()
    {
        // Bonus 2 example from the task uses GrandTotal 7698.02 for this delivery.
        var shipment = new Shipment("480100d2-4d5d-460e-ab5a-cb3e54bb484a", FuelType.Diesel, ClientType.Private,
            new DateOnly(2023, 12, 31), 5000m, 90m, 0.91m);

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(new PriceBreakdown(4550.00m, 162.00m, 1650.00m, 1336.02m, 2986.02m, 7698.02m), result);
    }

    [Fact]
    public void Calculate_DiscountExampleFromTask_RoundsNetPriceOnlyOnce()
    {
        // 6200 * 0.8775 * 0.95 = 5168.475 -> 5168.48 (rounding the discount first would give 5168.47)
        var shipment = new Shipment("e8ea02fe-6f12-487f-9500-d2959f8b72a0", FuelType.Gasoline, ClientType.Private,
            new DateOnly(2024, 4, 3), 6200m, 63.7m, 0.8775m);

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(new PriceBreakdown(5168.48m, 114.66m, 2914.00m, 1885.34m, 4799.34m, 10082.48m), result);
    }

    [Fact]
    public void Calculate_SmallLoad_AddsFeeToLogistics()
    {
        var shipment = new Shipment("f19235e4-edf1-46df-81d6-67c644ee65c7", FuelType.Lpg, ClientType.Private,
            new DateOnly(2024, 2, 29), 800m, 60m, 0.52m);

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(new PriceBreakdown(416.00m, 258.00m, 144.00m, 188.14m, 332.14m, 1006.14m), result);
    }

    // ---- Boundaries: one rule per test ----

    public static TheoryData<decimal, decimal> DiscountCases => new()
    {
        { 5000m, 5000.00m },   // exactly 5000: no discount
        { 5001m, 4750.95m },   // over 5000: 5%
        { 20000m, 19000.00m }, // exactly 20000: still 5%
        { 20001m, 18000.90m }, // over 20000: 10%
    };

    [Theory]
    [MemberData(nameof(DiscountCases))]
    public void Calculate_DiscountDependsOnVolume(decimal volume, decimal expectedNetFuelPrice)
    {
        var shipment = BaseShipment with { Volume = volume };

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(expectedNetFuelPrice, result.NetFuelPrice);
    }

    public static TheoryData<decimal, decimal> SmallLoadCases => new()
    {
        { 999m, 168.00m }, // under 1000: 10 km * 1.80 + 150.00 fee
        { 1000m, 18.00m }, // exactly 1000: no fee
    };

    [Theory]
    [MemberData(nameof(SmallLoadCases))]
    public void Calculate_SmallLoadFeeDependsOnVolume(decimal volume, decimal expectedLogisticsCost)
    {
        var shipment = BaseShipment with { Volume = volume };

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(expectedLogisticsCost, result.LogisticsCost);
    }

    public static TheoryData<FuelType, decimal> ExciseCases => new()
    {
        { FuelType.Gasoline, 470.00m }, // 1000 * 0.47
        { FuelType.Diesel, 330.00m },   // 1000 * 0.33
        { FuelType.Lpg, 180.00m },      // 1000 * 0.18
    };

    [Theory]
    [MemberData(nameof(ExciseCases))]
    public void Calculate_ExciseDependsOnFuelType(FuelType type, decimal expectedExcise)
    {
        var shipment = BaseShipment with { Type = type };

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(expectedExcise, result.Excise);
    }

    // VAT base for BaseShipment: 1000.00 + 18.00 + 330.00 = 1348.00
    public static TheoryData<DateOnly, decimal> PrivateVatCases => new()
    {
        { new DateOnly(2023, 12, 31), 283.08m }, // last day before the change: 21%
        { new DateOnly(2024, 1, 1), 310.04m },   // the change date itself: 23%
    };

    [Theory]
    [MemberData(nameof(PrivateVatCases))]
    public void Calculate_PrivateVatDependsOnDate(DateOnly date, decimal expectedVat)
    {
        var shipment = BaseShipment with { Date = date };

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(expectedVat, result.Vat);
    }

    [Fact]
    public void Calculate_ExemptClient_PaysNoVat()
    {
        var shipment = BaseShipment with { Client = ClientType.Exempt };

        var result = PriceCalculator.Calculate(shipment, PricingRules.Default);

        Assert.Equal(0m, result.Vat);
        Assert.Equal(result.Excise, result.TotalTax);
    }

    // ---- Task 2 custom rules ----

    [Fact]
    public void Calculate_CustomRules_ChangeOnlyGasolineExcise()
    {
        var gasoline = BaseShipment with { Type = FuelType.Gasoline };
        var diesel = BaseShipment with { Type = FuelType.Diesel };

        Assert.Equal(520.00m, PriceCalculator.Calculate(gasoline, CustomRules).Excise); // 1000 * 0.52
        Assert.Equal(330.00m, PriceCalculator.Calculate(diesel, CustomRules).Excise);   // unchanged
    }

    // ---- TryCalculate ----

    [Fact]
    public void TryCalculate_NormalShipment_ReturnsSameAsCalculate()
    {
        bool calculated = PriceCalculator.TryCalculate(BaseShipment, PricingRules.Default, out PriceBreakdown? price);

        Assert.True(calculated);
        Assert.Equal(PriceCalculator.Calculate(BaseShipment, PricingRules.Default), price);
    }

    [Fact]
    public void TryCalculate_ResultTooBigForDecimal_ReturnsFalse()
    {
        // Valid on its own, but volume * basePrice is bigger than decimal.MaxValue.
        var shipment = BaseShipment with { Volume = decimal.MaxValue, BasePrice = 2m };

        bool calculated = PriceCalculator.TryCalculate(shipment, PricingRules.Default, out PriceBreakdown? price);

        Assert.False(calculated);
        Assert.Null(price);
    }

    [Fact]
    public void Calculate_CustomRules_ExemptClientStillPaysNoVat()
    {
        var shipment = BaseShipment with { Client = ClientType.Exempt };

        var result = PriceCalculator.Calculate(shipment, CustomRules);

        Assert.Equal(0m, result.Vat);
    }

    // ---- PriceAll: many shipments with the same rules ----

    [Fact]
    public void PriceAll_KeepsInputOrderAndSeparatesShipmentsTooBigToCalculate()
    {
        var first = BaseShipment with { Id = "first" };
        var tooBig = BaseShipment with { Id = "too-big", Volume = decimal.MaxValue, BasePrice = 2m };
        var last = BaseShipment with { Id = "last" };

        PricingResult result = PriceCalculator.PriceAll([first, tooBig, last], PricingRules.Default);

        Assert.Equal(["first", "last"], result.Priced.Select(priced => priced.Shipment.Id));
        Assert.Equal(["too-big"], result.Failed.Select(shipment => shipment.Id));
    }

    [Fact]
    public void PriceAll_UsesTheGivenRules()
    {
        var gasoline = BaseShipment with { Type = FuelType.Gasoline };

        PricingResult result = PriceCalculator.PriceAll([gasoline], CustomRules);

        Assert.Equal(PriceCalculator.Calculate(gasoline, CustomRules), result.Priced[0].Price);
    }

    [Fact]
    public void PriceAll_NoShipments_ReturnsEmptyLists()
    {
        PricingResult result = PriceCalculator.PriceAll([], PricingRules.Default);

        Assert.Empty(result.Priced);
        Assert.Empty(result.Failed);
    }
}
