using FuelDeliveryPricing.Parsing;

namespace FuelDeliveryPricing.Input;

// Asks questions and reads answers one line at a time, asking again after an invalid answer.
// It takes a TextReader and a TextWriter instead of using Console directly, so tests can
// give it prepared answers. Program passes AnswerReader.FromConsole() and Console.Out.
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

    // Shows the question and reads one line. ReadLine returns null when there is no more input.
    // Spaces (and a stray "\r" from Windows) around the answer are removed.
    private string? Ask(string question)
    {
        output.Write(question + " ");
        return input.ReadLine()?.Trim();
    }
}
