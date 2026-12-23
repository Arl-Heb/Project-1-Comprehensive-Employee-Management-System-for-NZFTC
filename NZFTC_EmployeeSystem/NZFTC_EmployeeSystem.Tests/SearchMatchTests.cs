using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class SearchMatchTests
{
    [Theory]
    [InlineData("lea", "Leave", "", 4)]
    [InlineData("nga", "Hana Ngata", "", 3)]
    [InlineData("ngata han", "Hana Ngata", "", 3)]
    [InlineData("ana", "Hana Ngata", "", 2)]
    [InlineData("payslip", "My Pay", "payslips wages", 1)]
    [InlineData("pay", "Calendar", "", 0)]
    [InlineData("  ", "Calendar", "", 0)]
    public void BetterFitsScoreHigher(string typed, string title, string otherWords, int score) =>
        Assert.Equal(score, SearchMatch.Score(typed, title, otherWords));

    [Fact]
    public void BestComesFirstAndTiesKeepTheirOrder()
    {
        string[] titles = ["Holiday pay", "Pay", "Payroll", "News"];
        Assert.Equal(["Pay", "Payroll", "Holiday pay"], SearchMatch.Best(titles, t => SearchMatch.Score("pay", t), 5));
        Assert.Equal(["Pay"], SearchMatch.Best(titles, t => SearchMatch.Score("pay", t), 1));
    }
}
