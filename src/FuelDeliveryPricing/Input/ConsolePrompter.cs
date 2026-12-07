using System.Globalization;
using FuelDeliveryPricing.Parsing;

namespace FuelDeliveryPricing.Input;

// Asks questions and reads answers one line at a time, asking again after an invalid answer.
// It takes a TextReader and a TextWriter instead of using Console directly, so tests can
// give it prepared answers. Program passes Console.In and Console.Out.
public sealed class ConsolePrompter(TextReader input, TextWriter output)
{
    // Returns null if the input ends before a valid answer is given,
    // so the program can stop instead of asking forever.
    public decimal? AskNonNegativeNumber(string question)
    {
        while (true)
        {
            string? answer = Ask(question);
            if (answer is null)
            {
                return null;
            }

            if (NumberParser.TryParseNonNegative(answer, out decimal value))
            {
                return value;
            }

            output.WriteLine("Error: enter a number that is 0 or more, with a dot for decimals (for example 25 or 0.52).");
        }
    }

    // Accepts both date formats. If notBefore is given, earlier dates are rejected too.
    // Returns null if the input ends before a valid answer is given.
    public DateOnly? AskDate(string question, DateOnly? notBefore = null)
    {
        while (true)
        {
            string? answer = Ask(question);
            if (answer is null)
            {
                return null;
            }

            if (!DateParser.TryParse(answer, out DateOnly date))
            {
                output.WriteLine("Error: enter a real date as YYYY-MM-DD or DD/MM/YYYY.");
                continue;
            }

            if (notBefore is not null && date < notBefore)
            {
                // Invariant culture: some computer settings use another calendar (Thai shows 2024 as 2567).
                string earliest = notBefore.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                output.WriteLine($"Error: the date cannot be before {earliest}.");
                continue;
            }

            return date;
        }
    }

    // Shows the question and reads one line. ReadLine returns null when there is no more input.
    // Spaces (and a stray "\r" from Windows) around the answer are removed.
    private string? Ask(string question)
    {
        output.Write(question + " ");
        return input.ReadLine()?.Trim();
    }
}
