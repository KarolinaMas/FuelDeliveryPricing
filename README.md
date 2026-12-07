# Fuel Delivery Pricing

A C# (.NET 10) console program. It reads fuel deliveries from `shipments.json`, prices every valid delivery, and writes the prices and the rejected records to CSV files.

## Parts done

- **Task 1:** standard prices, written to `output/task1.csv`
- **Task 2:** what-if prices with a custom VAT rate and gasoline excise, written to `output/task2.csv`
- **Bad data:** rejected records, written to `output/errors.csv` (always written)

Bonus 1 and Bonus 2 are **not** done. The program does not ask the Bonus 1 questions and does not read `payments.json`. The sample `payments.json` stays in the repository only because it came with the task.

## How to run

The only requirement is the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

1. Clone or download this repository.
2. Open a terminal in the repository folder. It contains the sample `shipments.json`.
3. Run:

```
dotnet run --project src/FuelDeliveryPricing
```

The program reads `shipments.json` from the folder it is started in and writes the `output` folder there. To use other data, start it from the folder that holds your `shipments.json` and give the path to the project, for example `dotnet run --project C:\path\to\repository\src\FuelDeliveryPricing`.

After Task 1, the program asks two questions. Each answer is one line:

```
Enter custom VAT rate for Private clients (%):
Enter custom Excise rate for Gasoline:
```

The answers can also be piped. Extra lines, such as the Bonus 1 dates, are ignored:

```powershell
# PowerShell
"25","0.52","2024-01-01","2024-01-31" | dotnet run --project src/FuelDeliveryPricing
```

```bash
# Linux, macOS
printf "25\n0.52\n" | dotnet run --project src/FuelDeliveryPricing
```

The program ends by itself. Exit code 0 means all three files were written. Exit code 1 means the program stopped with a message, for one of these reasons:

- `shipments.json` is missing, is not valid JSON, or is not a JSON array.
- An output file cannot be written, for example because it is open in Excel.
- The input ended before both answers were given.

To run the unit tests (xUnit):

```
dotnet test
```

## How the date formats are handled

- Exactly two formats are accepted: `YYYY-MM-DD` and `DD/MM/YYYY`. The day comes first, so `03/04/2024` is 3 April 2024.
- Dates are parsed with `DateOnly.TryParseExact` and the invariant culture, so the computer's regional settings cannot change what is accepted. With Lithuanian settings, for example, .NET would otherwise also accept `03-04-2024`.
- The date must exist: `2023-02-30` is invalid and `2024-02-29` is valid.
- Everything else is `INVALID_DATE`: other separators (`2024/01/15`, `15.01.2024`), missing leading zeros (`2024-1-5`), a time part, spaces around the date (dates are not trimmed), and a value that is not a JSON string.
- PRIVATE clients pay 21% VAT for dates before 2024-01-01 and 23% from 2024-01-01.

## Calculation

- Money is kept in `decimal`, never in `float` or `double`.
- Every step is rounded half up to 2 decimals before the next step uses it. The net fuel price is calculated in one step, `volume * basePrice * (1 - discount rate)`, and rounded once.
- At the boundaries, exactly 5000 litres gets no discount, exactly 20000 litres gets 5%, and exactly 1000 litres pays no small load fee.
- All rates, limits and the VAT change date are in one place: [`PricingRules.cs`](src/FuelDeliveryPricing/Domain/PricingRules.cs). One delivery is priced by `PriceCalculator.Calculate(shipment, rules)` in [`PriceCalculator.cs`](src/FuelDeliveryPricing/Calculation/PriceCalculator.cs), which uses no files and no console.
- Task 2 makes a copy of the rules with the custom values. The VAT rate replaces both PRIVATE rates (EXEMPT stays at 0%), and the excise replaces only the gasoline rate. Task 2 prices the same deliveries as Task 1.

## Task 2 answers

- A valid answer is a number that is 0 or more, with a dot for decimals, such as `25` or `0.52`. Spaces around it are ignored.
- After an invalid answer the program shows an error and asks again. Invalid answers include text, an empty line, negative numbers, `0,52`, `1,000`, `1e2` and `25%`. A comma is rejected rather than read as a thousands separator, so `0,52` can never silently become 52.
- If piped answers start with a byte order mark, it is skipped. Windows PowerShell adds one when the console uses UTF-8.

## Output format

- Line 1 is the author's name and line 2 is the header. After them comes one row per delivery, in the order of the input file. Rejected deliveries appear only in `errors.csv`.
- Money always has exactly 2 decimals, a dot as the decimal separator and no thousands separator, whatever the computer's regional settings.
- Files are UTF-8 without a byte order mark, and every line ends with `\n` on every operating system.
- An id that contains a comma, a double quote or a line break is quoted as in RFC 4180, for example `"a,b"`. Normal ids, like UUIDs, are written as they are.

## Bad data: decisions for unclear cases

Each rejected record gets one code. When a record has several problems, the first match in this order is used:

1. An array item that is not an object, for example `null` or `5`: `MISSING_FIELD` with an empty ShipmentID.
2. `id` is missing, `null` or `""`: `MISSING_FIELD` with an empty ShipmentID.
3. `id` is not a string, for example `123`: `INVALID_VALUE`, with the raw JSON value (`123`) as the ShipmentID.
4. `DUPLICATE_ID`: the same id text appeared earlier in the file. Ids are compared exactly: they are case-sensitive and not trimmed. The first occurrence counts even if it was invalid, and a later duplicate is `DUPLICATE_ID` even if it has other problems too.
5. Any other field is missing or `null`: `MISSING_FIELD`.
6. `UNKNOWN_TYPE`
7. `UNKNOWN_CLIENT`
8. `INVALID_DATE`
9. `INVALID_VALUE`

More rules:

- `type` and `client` ignore upper and lower case and spaces around the value. An empty string, or a value that is not a string (for example `5`), counts as unknown, not as missing.
- `volume`, `distance` and `basePrice` must be JSON numbers. A number given as text (`"6200"`), `true` or an array is `INVALID_VALUE`. Volume must be above 0. Distance and basePrice may be 0 but not negative. Decimal and exponent forms such as `0.5` and `1e3` are accepted.
- Field names are case-sensitive, so `"Volume"` counts as missing. Extra fields are ignored. If a record has the same field twice, the last value is used, as in most JSON readers.
- A trailing comma or a comment in the JSON does not make the file unreadable.

## Known limitations

- `decimal` holds numbers up to about 7.9 × 10^28, and a larger value in the file is `INVALID_VALUE`. A record whose values fit but whose price does not is also `INVALID_VALUE`. However, it is listed at the end of `errors.csv`, not at its place in the input order.
- In Task 2, a rate so large that a price does not fit leaves that delivery out of `task2.csv`, and the program prints a warning.
- `decimal` cannot store volumes smaller than about 10^-28. They become 0 and are rejected as `INVALID_VALUE`.
- If a run stops early, files from an earlier run are not deleted from `output`.

## Project structure

```
src/FuelDeliveryPricing/
  Program.cs     Runs the tasks: reads the file, asks the questions, writes the CSV files
  Domain/        Data types, and PricingRules with all rates, limits and dates
  Calculation/   PriceCalculator (one delivery, no files or console) and Money (rounding)
  Parsing/       ShipmentReader (JSON validation), DateParser, NumberParser
  Input/         ConsolePrompter (asks again after an invalid answer), AnswerReader (standard input)
  Output/        CsvWriter (CSV format) and ReportRows (the rows of each file)
tests/FuelDeliveryPricing.Tests/
                 xUnit tests, including the examples from the task
```

## AI usage

I used **Claude Code**, Anthropic's AI coding assistant, in VS Code as a tutor and pair programmer. I used it to help plan the project, explain C# and .NET topics, review my code, and write some parts of the code and tests. I went through all of the code line by line before committing it.
