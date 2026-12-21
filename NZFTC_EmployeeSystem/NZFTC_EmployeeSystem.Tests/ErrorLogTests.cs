using NZFTC_EmployeeSystem;
using Xunit;

public class ErrorLogTests
{
    [Fact]
    public void MessageForTheUserHasNoTechnicalDetail()
    {
        var ex = new InvalidOperationException("SQLite Error 1: 'no such table: Employees'");
        string shown = ErrorLog.Write(ex);
        Assert.DoesNotContain("SQLite", shown);
        Assert.Contains("error log", shown);
    }

    [Fact]
    public void FullDetailGoesToTheLogFile()
    {
        var ex = new InvalidOperationException("detail-" + Guid.NewGuid());
        ErrorLog.Write(ex);
        Assert.Contains(ex.Message, File.ReadAllText(ErrorLog.FilePath));
    }
}
