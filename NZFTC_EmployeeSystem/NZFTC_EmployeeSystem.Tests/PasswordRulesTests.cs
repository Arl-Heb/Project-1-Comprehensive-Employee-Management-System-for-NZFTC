using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class PasswordRulesTests
{
    [Theory]
    [InlineData("old-password", "correct horse", "correct horse", null)]
    [InlineData("", "correct horse", "correct horse", "use now")]
    [InlineData("old-password", "short", "short", "at least 8")]
    [InlineData("old-password", "         ", "         ", "at least 8")]
    [InlineData("old-password", "old-password", "old-password", "same as")]
    [InlineData("old-password", "Hana12345", "Hana12345", "username")]
    [InlineData("old-password", "correct horse", "correct house", "don't match")]
    public void SaysWhatIsWrong(string current, string chosen, string repeated, string? expected)
    {
        var problem = PasswordRules.Problem(current, chosen, repeated, "hana");
        if (expected == null)
            Assert.Null(problem);
        else
            Assert.Contains(expected, problem);
    }
}
