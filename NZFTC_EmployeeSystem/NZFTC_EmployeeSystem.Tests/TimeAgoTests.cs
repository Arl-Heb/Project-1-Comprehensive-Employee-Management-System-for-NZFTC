using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class TimeAgoTests
{
    [Theory]
    [InlineData("2026-12-23 14:29:40", "Just now")]
    [InlineData("2026-12-23 14:29:00", "1 minute ago")]
    [InlineData("2026-12-23 13:45:00", "45 minutes ago")]
    [InlineData("2026-12-23 09:15:00", "5 hours ago")]
    [InlineData("2026-12-20 09:15:00", "20 December 2026")]
    public void ReadsLikeAPersonWouldSayIt(string then, string expected) =>
        Assert.Equal(expected, TimeAgo.InWords(DateTime.Parse(then), new DateTime(2026, 12, 23, 14, 30, 0)));

    [Fact]
    public void LateLastNightIsYesterdayAndNotHoursAgo() =>
        Assert.StartsWith("Yesterday", TimeAgo.InWords(new DateTime(2026, 12, 22, 23, 0, 0), new DateTime(2026, 12, 23, 1, 0, 0)));
}
