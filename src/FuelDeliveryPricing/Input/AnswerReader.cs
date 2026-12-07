using System.Text;

namespace FuelDeliveryPricing.Input;

// Decides where the answers to the questions are read from.
public static class AnswerReader
{
    // Typed answers use the normal console reader.
    // Piped answers (for example "25","0.52" | program) can start with a byte order mark (BOM):
    // Windows PowerShell puts one in front of them when the console uses UTF-8. Console.In would
    // keep it, so "25" would arrive as "﻿25", be rejected, and every later answer would move
    // one question down.
    public static TextReader FromConsole() =>
        Console.IsInputRedirected ? FromStream(Console.OpenStandardInput()) : Console.In;

    // Reads the bytes as UTF-8 (answers like 25 or 2024-01-31 are plain ASCII, which is the same
    // in UTF-8). If the bytes start with a BOM, it is skipped; a UTF-16 BOM also switches the
    // reader to UTF-16 (Windows PowerShell's > saves files that way).
    public static TextReader FromStream(Stream stream) =>
        new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
}
