using NZFTC_EmployeeSystem.Data;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class CompanyInfoTests
{
    [Fact]
    public void ShowsTheOriginalDetailsUntilSomeoneEditsThem()
    {
        var info = CompanyInfo.Load(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        Assert.Equal("0800-123-666", info.SupportNumber);
    }

    [Fact]
    public void EditsAreStillThereNextTime()
    {
        string path = Path.GetTempFileName();
        try
        {
            new CompanyInfo { Address = "1 Queen Street, Tāmaki Makaurau" }.Save(path);

            var loaded = CompanyInfo.Load(path);
            Assert.Equal("1 Queen Street, Tāmaki Makaurau", loaded.Address);
            Assert.Equal("0800-123-666", loaded.SupportNumber);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
