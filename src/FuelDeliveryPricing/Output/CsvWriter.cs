using System.Globalization;
using System.Text;

namespace FuelDeliveryPricing.Output;

public static class CsvWriter
{
    // The first line of every output file.
    public const string AuthorLine = "Karolina_Mascinskaite";

    // UTF-8 without the 3 invisible "byte order mark" bytes, so the first line is exactly the name.
    private static readonly Encoding Utf8WithoutBom = new UTF8Encoding(
        encoderShouldEmitUTF8Identifier: false
    );

    // Characters that would break a CSV field if written as they are.
    private static readonly char[] SpecialCharacters = [',', '"', '\r', '\n'];

    // Writes the author line, the header and one line per row.
    // Creates the folder if it does not exist and replaces the file if it does.
    public static void Write(string path, string header, IEnumerable<IReadOnlyList<string>> rows)
    {
        string? folder = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder); // does nothing if the folder already exists
        }

        File.WriteAllText(path, BuildContent(header, rows), Utf8WithoutBom);
    }

    // Builds the whole file as text. Kept separate from Write so it can be tested without files.
    // Lines end with "\n" on every operating system, so the output is the same everywhere.
    public static string BuildContent(string header, IEnumerable<IReadOnlyList<string>> rows)
    {
        var builder = new StringBuilder();
        builder.Append(AuthorLine).Append('\n');
        builder.Append(header).Append('\n');

        foreach (IReadOnlyList<string> row in rows)
        {
            builder.Append(string.Join(",", row.Select(Escape))).Append('\n');
        }

        return builder.ToString();
    }

    // Money: always 2 decimals, a dot as the separator and no thousands separator,
    // whatever the computer's regional settings are (for example 10007.28).
    public static string FormatMoney(decimal value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    // A field with a comma, a quote or a line break is wrapped in quotes, and quotes inside it
    // are doubled (the usual CSV rule). Normal values, like every UUID, are written unchanged.
    public static string Escape(string field)
    {
        if (field.IndexOfAny(SpecialCharacters) < 0)
        {
            return field;
        }

        return "\"" + field.Replace("\"", "\"\"") + "\"";
    }
}
