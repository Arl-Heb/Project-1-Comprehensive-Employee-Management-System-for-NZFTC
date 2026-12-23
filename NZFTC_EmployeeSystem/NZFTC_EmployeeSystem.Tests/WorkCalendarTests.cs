using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class WorkCalendarTests
{
    private static DateTime Day(string text) => DateTime.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("New Year's Day", "2027-01-01")]
    [InlineData("Day after New Year's Day (observed)", "2027-01-04")]
    [InlineData("Waitangi Day (observed)", "2027-02-08")]
    [InlineData("Good Friday", "2027-03-26")]
    [InlineData("Easter Monday", "2027-03-29")]
    [InlineData("ANZAC Day (observed)", "2027-04-26")]
    [InlineData("King's Birthday", "2027-06-07")]
    [InlineData("Matariki", "2027-06-25")]
    [InlineData("Labour Day", "2027-10-25")]
    [InlineData("Christmas Day (observed)", "2027-12-27")]
    [InlineData("Boxing Day (observed)", "2027-12-28")]
    [InlineData("New Year's Day (observed)", "2028-01-03")]
    [InlineData("Day after New Year's Day (observed)", "2028-01-04")]
    [InlineData("Boxing Day (observed)", "2026-12-28")]
    [InlineData("Wellington Anniversary Day", "2026-01-19")]
    [InlineData("Auckland Anniversary Day", "2026-01-26")]
    [InlineData("Canterbury Anniversary Day", "2025-11-14")]
    public void PublicHolidaysFallOnTheOfficialDate(string name, string date)
    {
        var holiday = WorkCalendar.ForYear(Day(date).Year).Single(h => h.Name == name);
        Assert.Equal(Day(date), holiday.Date);
    }

    [Fact]
    public void NoPublicHolidayFallsOnAWeekendOrOnTopOfAnother()
    {
        for (int year = 2025; year <= 2035; year++)
        {
            var national = WorkCalendar.ForYear(year).Where(h => h.IsNational).ToList();
            Assert.Equal(11, national.Count);
            Assert.All(national, h => Assert.DoesNotContain(h.Date.DayOfWeek, new[] { DayOfWeek.Saturday, DayOfWeek.Sunday }));
            Assert.Equal(national.Count, national.Select(h => h.Date).Distinct().Count());
            Assert.Equal(DayOfWeek.Friday, national.Single(h => h.Name == "Matariki").Date.DayOfWeek);
        }
    }

    [Theory]
    [InlineData("2027-01-11", "2027-01-15", 5)] // an ordinary week
    [InlineData("2027-01-15", "2027-01-18", 2)] // Friday to Monday
    [InlineData("2027-01-16", "2027-01-17", 0)] // a weekend
    [InlineData("2026-12-24", "2026-12-29", 2)] // Christmas and observed Boxing Day in between
    [InlineData("2027-02-08", "2027-02-08", 0)] // Waitangi Day, observed
    public void LeaveOnlyCountsWorkingDays(string start, string end, int expected)
    {
        Assert.Equal(expected, WorkCalendar.WorkingDays(Day(start), Day(end)));
    }

    [Theory]
    [InlineData(-1, "Passed")]
    [InlineData(0, "Today")]
    [InlineData(1, "Tomorrow")]
    [InlineData(13, "In 13 days")]
    [InlineData(14, "In 2 weeks")]
    [InlineData(22, "In 3 weeks")]
    [InlineData(59, "In 8 weeks")]
    [InlineData(61, "In 2 months")]
    public void CountdownNeverSaysLongerThanItIs(int days, string expected)
    {
        var today = new DateTime(2026, 12, 23);
        Assert.Equal(expected, WorkCalendar.Countdown(today.AddDays(days), today));
    }
}
