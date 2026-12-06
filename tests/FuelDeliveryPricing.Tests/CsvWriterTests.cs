using System.Globalization;
using FuelDeliveryPricing.Output;

namespace FuelDeliveryPricing.Tests;

public class CsvWriterTests
{
    public static TheoryData<decimal, string> MoneyCases =>
        new()
        {
            { 5814m, "5814.00" }, // always 2 decimals
            { 10007.28m, "10007.28" }, // no thousands separator
            { 1234567.5m, "1234567.50" },
            { 0.1m, "0.10" },
            { 0m, "0.00" },
        };

    [Theory]
    [MemberData(nameof(MoneyCases))]
    public void FormatMoney_TwoDecimalsWithDot(decimal value, string expected)
    {
        Assert.Equal(expected, CsvWriter.FormatMoney(value));
    }

    [Fact]
    public void FormatMoney_UsesDotEvenWhenComputerUsesComma()
    {
        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            // Lithuanian settings: comma as decimal separator, space as thousands separator.
            CultureInfo.CurrentCulture = new CultureInfo("lt-LT");

            Assert.Equal("10007.28", CsvWriter.FormatMoney(10007.28m));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Theory]
    [InlineData("4fc31099-170f-45f8-80b4-45b3367ea45d", "4fc31099-170f-45f8-80b4-45b3367ea45d")]
    [InlineData("", "")]
    [InlineData("a,b", "\"a,b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    [InlineData("line\nbreak", "\"line\nbreak\"")]
    public void Escape_QuotesOnlyFieldsThatNeedIt(string field, string expected)
    {
        Assert.Equal(expected, CsvWriter.Escape(field));
    }

    [Fact]
    public void BuildContent_WritesNameHeaderAndRows()
    {
        string[][] rows =
        [
            ["4fc31099-170f-45f8-80b4-45b3367ea45d", "5814.00", "162.00", "4031.28", "10007.28"],
            ["a,b", "1.00", "2.00", "3.00", "6.00"],
        ];

        string content = CsvWriter.BuildContent(
            "ShipmentID,NetFuelPrice,LogisticsCost,TotalTax,GrandTotal",
            rows
        );

        Assert.Equal(
            "Karolina_Mascinskaite\n"
                + "ShipmentID,NetFuelPrice,LogisticsCost,TotalTax,GrandTotal\n"
                + "4fc31099-170f-45f8-80b4-45b3367ea45d,5814.00,162.00,4031.28,10007.28\n"
                + "\"a,b\",1.00,2.00,3.00,6.00\n",
            content
        );
    }

    [Fact]
    public void BuildContent_NoRows_WritesOnlyNameAndHeader()
    {
        string content = CsvWriter.BuildContent("ShipmentID,ErrorCode", []);

        Assert.Equal("Karolina_Mascinskaite\nShipmentID,ErrorCode\n", content);
    }

    [Fact]
    public void Write_CreatesFolderAndWritesUtf8WithoutBom()
    {
        // A unique temporary folder, so the test never touches real files.
        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        string path = Path.Combine(root, "output", "test.csv");
        try
        {
            CsvWriter.Write(path, "A,B", [["1", "2"]]);

            byte[] bytes = File.ReadAllBytes(path);
            Assert.Equal((byte)'K', bytes[0]); // the file starts with the name, not with a BOM
            Assert.Equal("Karolina_Mascinskaite\nA,B\n1,2\n", File.ReadAllText(path));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
