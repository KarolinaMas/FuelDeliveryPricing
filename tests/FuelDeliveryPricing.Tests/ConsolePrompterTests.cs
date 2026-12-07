using System.Globalization;
using FuelDeliveryPricing.Input;

namespace FuelDeliveryPricing.Tests;

public class ConsolePrompterTests
{
    // Creates a prompter that reads the given text as if a user typed it.
    // StringWriter collects everything the prompter prints, so tests can check it.
    private static ConsolePrompter CreatePrompter(string typedInput, out StringWriter printed)
    {
        printed = new StringWriter();
        return new ConsolePrompter(new StringReader(typedInput), printed);
    }

    private static int CountErrors(StringWriter printed) =>
        printed.ToString().Split("Error:").Length - 1;

    [Fact]
    public void AskNonNegativeNumber_ValidAnswer_ReturnsIt()
    {
        ConsolePrompter prompter = CreatePrompter("25\n", out StringWriter printed);

        decimal? answer = prompter.AskNonNegativeNumber("Enter custom VAT rate for Private clients (%):");

        Assert.Equal(25m, answer);
        Assert.Equal("Enter custom VAT rate for Private clients (%): ", printed.ToString());
    }

    [Fact]
    public void AskNonNegativeNumber_InvalidAnswers_ShowsErrorAndAsksAgain()
    {
        ConsolePrompter prompter = CreatePrompter("abc\n-1\n0,52\n0.52\n", out StringWriter printed);

        decimal? answer = prompter.AskNonNegativeNumber("Excise:");

        Assert.Equal(0.52m, answer);
        Assert.Equal(3, CountErrors(printed));
    }

    [Theory]
    [InlineData("  25  \n")] // spaces around the answer
    [InlineData("25\r\n")] // Windows line ending
    [InlineData("25")] // last line without a line ending
    public void AskNonNegativeNumber_IgnoresSpacesAndLineEndings(string typedInput)
    {
        ConsolePrompter prompter = CreatePrompter(typedInput, out _);

        Assert.Equal(25m, prompter.AskNonNegativeNumber("VAT:"));
    }

    [Theory]
    [InlineData("")] // no input at all
    [InlineData("abc\n-5\n")] // only invalid answers, then the input ends
    public void AskNonNegativeNumber_InputEnds_ReturnsNullInsteadOfLoopingForever(string typedInput)
    {
        ConsolePrompter prompter = CreatePrompter(typedInput, out _);

        Assert.Null(prompter.AskNonNegativeNumber("VAT:"));
    }

    [Fact]
    public void AskDate_InvalidThenValid_ReturnsValidDate()
    {
        ConsolePrompter prompter = CreatePrompter("2024-02-30\nyesterday\n31/01/2024\n", out StringWriter printed);

        DateOnly? answer = prompter.AskDate("Start date:");

        Assert.Equal(new DateOnly(2024, 1, 31), answer);
        Assert.Equal(2, CountErrors(printed));
    }

    [Fact]
    public void AskDate_BeforeNotBefore_AsksAgain_SameDayIsAllowed()
    {
        ConsolePrompter prompter = CreatePrompter("2024-01-31\n2024-02-01\n", out StringWriter printed);

        DateOnly? answer = prompter.AskDate("End date:", notBefore: new DateOnly(2024, 2, 1));

        Assert.Equal(new DateOnly(2024, 2, 1), answer);
        Assert.Equal(1, CountErrors(printed));
    }

    [Fact]
    public void AskDate_ErrorMessage_ShowsYearAsTypedEvenWithThaiSettings()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            // Thai settings use the Buddhist calendar, where 2024 is 2567.
            CultureInfo.CurrentCulture = new CultureInfo("th-TH");
            ConsolePrompter prompter = CreatePrompter("2024-01-31\n2024-02-01\n", out StringWriter printed);

            prompter.AskDate("End date:", notBefore: new DateOnly(2024, 2, 1));

            Assert.Contains("the date cannot be before 2024-02-01.", printed.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void AskDate_InputEnds_ReturnsNull()
    {
        ConsolePrompter prompter = CreatePrompter("not a date\n", out _);

        Assert.Null(prompter.AskDate("Start date:"));
    }
}
