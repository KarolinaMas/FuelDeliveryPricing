using System.Text;
using FuelDeliveryPricing.Input;

namespace FuelDeliveryPricing.Tests;

public class AnswerReaderTests
{
    private const string Answers = "25\r\n0.52\r\n";

    // The bytes a tool sends: a byte order mark (BOM) or nothing, then the answers.
    private static byte[] Piped(byte[] byteOrderMark, byte[] answers) => [.. byteOrderMark, .. answers];

    // The same two answers, the way different tools pipe them into the program.
    public static TheoryData<byte[]> PipedAnswers =>
        new()
        {
            // No BOM: Git Bash printf, Linux, macOS.
            Piped([], Encoding.UTF8.GetBytes(Answers)),
            // UTF-8 BOM first: Windows PowerShell when the console uses UTF-8 (code page 65001).
            Piped([0xEF, 0xBB, 0xBF], Encoding.UTF8.GetBytes(Answers)),
            // UTF-16 BOM first, then UTF-16 text (.NET calls UTF-16 "Unicode"):
            // a file saved with > in Windows PowerShell.
            Piped([0xFF, 0xFE], Encoding.Unicode.GetBytes(Answers)),
        };

    [Theory]
    [MemberData(nameof(PipedAnswers))]
    public void FromStream_ReadsTheSameAnswersWithOrWithoutByteOrderMark(byte[] piped)
    {
        TextReader reader = AnswerReader.FromStream(new MemoryStream(piped));
        var prompter = new ConsolePrompter(reader, TextWriter.Null);

        Assert.Equal(25m, prompter.AskNonNegativeNumber("VAT:"));
        Assert.Equal(0.52m, prompter.AskNonNegativeNumber("Excise:"));
    }
}
