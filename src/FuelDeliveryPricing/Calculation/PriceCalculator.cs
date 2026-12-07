using System.Diagnostics.CodeAnalysis;
using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Calculation;

public static class PriceCalculator
{
    // Prices every shipment with the same rules. Used by Task 1 (official rules)
    // and Task 2 (custom rules), so both go through exactly the same steps.
    public static PricingResult PriceAll(IEnumerable<Shipment> shipments, PricingRules rules)
    {
        var priced = new List<PricedShipment>();
        var failed = new List<Shipment>();

        foreach (Shipment shipment in shipments)
        {
            if (TryCalculate(shipment, rules, out PriceBreakdown? price))
            {
                priced.Add(new PricedShipment(shipment, price));
            }
            else
            {
                failed.Add(shipment);
            }
        }

        return new PricingResult(priced, failed);
    }

    // Like Calculate, but returns false instead of crashing when a result is too big for decimal
    // (about 7.9 * 10^28). Only absurd input values can cause this.
    public static bool TryCalculate(
        Shipment shipment,
        PricingRules rules,
        [NotNullWhen(true)] out PriceBreakdown? price
    )
    {
        try
        {
            price = Calculate(shipment, rules);
            return true;
        }
        catch (OverflowException)
        {
            price = null;
            return false;
        }
    }

    public static PriceBreakdown Calculate(Shipment shipment, PricingRules rules)
    {
        // 1. Net fuel price: discount applied in one step, rounded once at the end
        decimal discountRate = GetDiscountRate(shipment.Volume, rules);
        decimal netFuelPrice = Money.Round(
            shipment.Volume * shipment.BasePrice * (1 - discountRate)
        );

        // 2. Logistics cost
        decimal smallLoadFee = shipment.Volume < rules.SmallLoadThreshold ? rules.SmallLoadFee : 0m;
        decimal logisticsCost = Money.Round(
            shipment.Distance * rules.DeliveryPricePerKilometer + smallLoadFee
        );

        // 3. Excise
        decimal excisePerLitre = GetExcisePerLitre(shipment.Type, rules);
        decimal excise = Money.Round(shipment.Volume * excisePerLitre);

        // 4. VAT
        decimal vatRate = GetVatRate(shipment.Client, shipment.Date, rules);
        decimal vat = Money.Round((netFuelPrice + logisticsCost + excise) * vatRate);

        // 5. TotalTax
        decimal totalTax = Money.Round(excise + vat);

        // 6. GrandTotal
        decimal grandTotal = Money.Round(netFuelPrice + logisticsCost + totalTax);

        return new PriceBreakdown(netFuelPrice, logisticsCost, excise, vat, totalTax, grandTotal);
    }

    private static decimal GetDiscountRate(decimal volume, PricingRules rules)
    {
        if (volume > rules.LargeVolumeThreshold)
        {
            return rules.LargeVolumeDiscountRate;
        }

        if (volume > rules.MediumVolumeThreshold)
        {
            return rules.MediumVolumeDiscountRate;
        }

        return 0m;
    }

    private static decimal GetExcisePerLitre(FuelType type, PricingRules rules)
    {
        return type switch
        {
            FuelType.Gasoline => rules.GasolineExcisePerLitre,
            FuelType.Diesel => rules.DieselExcisePerLitre,
            FuelType.Lpg => rules.LpgExcisePerLitre,
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown fuel type"),
        };
    }

    private static decimal GetVatRate(ClientType client, DateOnly date, PricingRules rules)
    {
        return client switch
        {
            ClientType.Exempt => rules.ExemptVatRate,
            ClientType.Private => date < rules.VatChangeDate
                ? rules.PrivateVatRateBeforeChange
                : rules.PrivateVatRateFromChange,
            _ => throw new ArgumentOutOfRangeException(
                nameof(client),
                client,
                "Unknown client type"
            ),
        };
    }
}
