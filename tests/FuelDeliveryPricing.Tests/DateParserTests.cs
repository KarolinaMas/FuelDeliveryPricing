using FuelDeliveryPricing.Parsing;

namespace FuelDeliveryPricing.Tests;

public class DateParserTests
{
    [Theory]
    [InlineData("2024-07-04", 2024, 7, 4)]
    [InlineData("15/01/2024", 2024, 1, 15)]
    [InlineData("03/04/2024", 2024, 4, 3)] // day first: 3 April, not 4 March
    [InlineData("2024-02-29", 2024, 2, 29)] // leap day
    [InlineData("29/02/2024", 2024, 2, 29)] // leap day, other format
    public void TryParse_ValidDate_ReturnsTrueAndDate(string text, int year, int month, int day)
    {
        bool parsed = DateParser.TryParse(text, out DateOnly date);

        Assert.True(parsed);
        Assert.Equal(new DateOnly(year, month, day), date);
    }

    [Theory]
    [InlineData("2023-02-30")] // no 30 February (example from the task)
    [InlineData("2023-02-29")] // 2023 is not a leap year
    [InlineData("31/04/2024")] // April has 30 days
    [InlineData("2024-13-01")] // no month 13
    [InlineData("2024/01/15")] // year first, but with slashes
    [InlineData("03-04-2024")] // day first, but with dashes (accepted under lt-LT culture)
    [InlineData("15.01.2024")] // dots (accepted under de-DE culture)
    [InlineData("2024-1-5")] // missing leading zeros
    [InlineData(" 2024-01-01")] // leading space
    [InlineData("2024-01-01 ")] // trailing space
    [InlineData("2024-01-01T00:00")] // date with time
    [InlineData("")]
    [InlineData(null)]
    public void TryParse_InvalidDate_ReturnsFalse(string? text)
    {
        Assert.False(DateParser.TryParse(text, out _));
    }
}
