using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class CalendarMonthTests
{
    [Theory]
    [InlineData(2026, 12, 35)] // starts on a Tuesday
    [InlineData(2027, 2, 28)]  // exactly four weeks from Monday to Sunday
    [InlineData(2026, 8, 42)]  // starts on a Saturday, so it spills into six weeks
    public void ShowsWholeWeeksThatCoverTheMonth(int year, int month, int expectedDays)
    {
        var days = CalendarMonth.Days(new DateTime(year, month, 15));

        Assert.Equal(expectedDays, days.Count);
        Assert.Equal(DayOfWeek.Monday, days[0].DayOfWeek);
        Assert.Equal(DayOfWeek.Sunday, days[^1].DayOfWeek);
        Assert.Contains(new DateTime(year, month, 1), days);
        Assert.Contains(new DateTime(year, month, DateTime.DaysInMonth(year, month)), days);
    }
}
