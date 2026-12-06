using FuelDeliveryPricing.Calculation;

namespace FuelDeliveryPricing.Tests;

public class MoneyTests
{
    public static TheoryData<decimal, decimal> RoundCases =>
        new()
        {
            { 0.125m, 0.13m },
            { 897.685m, 897.69m }, // shipment b65135ab: 1003 * 0.895; ToEven would give 897.68
            { 4338.175m, 4338.18m },
            { 5168.475m, 5168.48m },
            { 1.23456m, 1.23m },
            { 5814.00m, 5814.00m }
        };

    [Theory]
    [MemberData(nameof(RoundCases))]
    public void Round_UsesHalfUpToTwoDecimals(decimal value, decimal expected)
    {
        Assert.Equal(expected, Money.Round(value));
    }
}
