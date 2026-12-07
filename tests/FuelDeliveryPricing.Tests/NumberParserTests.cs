using FuelDeliveryPricing.Parsing;

namespace FuelDeliveryPricing.Tests;

public class NumberParserTests
{
    public static TheoryData<string, decimal> ValidCases =>
        new()
        {
            { "25", 25m },
            { "0.52", 0.52m },
            { "0", 0m }, // 0 is not "below 0", so it is allowed
            { ".5", 0.5m },
            { "+3", 3m },
        };

    [Theory]
    [MemberData(nameof(ValidCases))]
    public void TryParseNonNegative_ValidNumber_ReturnsTrueAndValue(string text, decimal expected)
    {
        Assert.True(NumberParser.TryParseNonNegative(text, out decimal value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("-1")] // below 0
    [InlineData("-0.01")]
    [InlineData("0,52")] // comma is not the decimal separator (would otherwise silently become 52)
    [InlineData("1,000")] // no thousands separators
    [InlineData("1e2")] // no exponent
    [InlineData("25%")]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("99999999999999999999999999999999")] // too big for decimal
    public void TryParseNonNegative_InvalidText_ReturnsFalse(string? text)
    {
        Assert.False(NumberParser.TryParseNonNegative(text, out _));
    }
}
