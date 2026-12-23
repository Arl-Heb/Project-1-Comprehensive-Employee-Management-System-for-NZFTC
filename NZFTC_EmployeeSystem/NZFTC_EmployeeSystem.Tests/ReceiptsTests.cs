using NZFTC_EmployeeSystem.Data;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class ReceiptsTests
{
    [Theory]
    [InlineData("%PDF-1.7 receipt", true)]
    [InlineData("MZ this is a program", false)]
    [InlineData("", false)]
    public void ChecksWhatIsInTheFileAndNotItsName(string contents, bool isAllowed)
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName() + ".pdf");
        File.WriteAllText(path, contents);
        try
        {
            Assert.Equal(isAllowed, Receipts.Problem(path) == null);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void MissingFileIsAProblem() =>
        Assert.NotNull(Receipts.Problem(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())));

    [Theory]
    [InlineData(null)]
    [InlineData("gone.pdf")]
    [InlineData("../employee.db")]
    public void OnlyFindsSavedReceipts(string? name) =>
        Assert.Null(Receipts.Find(name));
}
