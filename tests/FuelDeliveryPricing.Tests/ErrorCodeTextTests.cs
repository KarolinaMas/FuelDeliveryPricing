using FuelDeliveryPricing.Domain;

namespace FuelDeliveryPricing.Tests;

public class ErrorCodeTextTests
{
    [Theory]
    [InlineData(ErrorCode.MissingField, "MISSING_FIELD")]
    [InlineData(ErrorCode.UnknownType, "UNKNOWN_TYPE")]
    [InlineData(ErrorCode.UnknownClient, "UNKNOWN_CLIENT")]
    [InlineData(ErrorCode.InvalidDate, "INVALID_DATE")]
    [InlineData(ErrorCode.InvalidValue, "INVALID_VALUE")]
    [InlineData(ErrorCode.DuplicateId, "DUPLICATE_ID")]
    public void ToCsvText_ReturnsExactCodeFromTask(ErrorCode code, string expected)
    {
        Assert.Equal(expected, ErrorCodeText.ToCsvText(code));
    }

    // Safety net: if a new error code is added but not mapped, ToCsvText throws and this test fails.
    [Fact]
    public void ToCsvText_HandlesEveryErrorCode()
    {
        foreach (ErrorCode code in Enum.GetValues<ErrorCode>())
        {
            Assert.False(string.IsNullOrEmpty(ErrorCodeText.ToCsvText(code)));
        }
    }
}
