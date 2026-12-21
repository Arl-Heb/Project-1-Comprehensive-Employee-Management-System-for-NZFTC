using NZFTC_EmployeeSystem;
using Xunit;

public class CsvTextTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"http://x\")", "'=HYPERLINK(\"\"http://x\"\")")]
    [InlineData("+cmd", "'+cmd")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("-2+3", "'-2+3")]
    public void FormulasAreTurnedIntoText(string input, string expected)
    {
        Assert.Equal(expected, CsvText.Escape(input));
    }

    [Theory]
    [InlineData("+64 21 123 4567")]
    [InlineData("-42")]
    [InlineData("Jane Smith")]
    public void NormalValuesAreUnchanged(string input)
    {
        Assert.Equal(input, CsvText.Escape(input));
    }

    [Fact]
    public void QuotesAreDoubledAndNewlinesFlattened()
    {
        Assert.Equal("Said \"\"hi\"\" then left", CsvText.Escape("Said \"hi\"\nthen left"));
    }

    [Fact]
    public void NullBecomesEmpty()
    {
        Assert.Equal("", CsvText.Escape(null));
    }
}
