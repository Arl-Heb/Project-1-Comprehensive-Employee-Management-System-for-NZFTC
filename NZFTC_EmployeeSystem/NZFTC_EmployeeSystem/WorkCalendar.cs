using System;
using System.Collections.Generic;
using System.Linq;

namespace NZFTC_EmployeeSystem
{
    /// <summary>One public holiday, on the day people actually get off work.</summary>
    public record PublicHoliday(string Name, DateTime Date, string Description, bool IsNational = true);

    /// <summary>
    /// Works out New Zealand public holidays for any year, how many working days
    /// a stretch of leave uses, and the "In 3 days" wording on the Holidays page.
    /// </summary>
    public static class WorkCalendar
    {
        // Matariki moves with the lunar calendar, so the dates are set in law
        // (Te Kāhui o Matariki Public Holiday Act 2022, which lists them up to 2052)
        private static readonly Dictionary<int, (int Month, int Day)> MatarikiDates = new()
        {
            [2025] = (6, 20), [2026] = (7, 10), [2027] = (6, 25), [2028] = (7, 14), [2029] = (7, 6),
            [2030] = (6, 21), [2031] = (7, 11), [2032] = (7, 2), [2033] = (6, 24), [2034] = (7, 7),
            [2035] = (6, 29)
        };

        public static List<PublicHoliday> ForYear(int year)
        {
            var newYear = new DateTime(year, 1, 1);
            var christmas = new DateTime(year, 12, 25);
            var easterSunday = EasterSunday(year);

            var holidays = new List<PublicHoliday>
            {
                PairedDay("New Year's Day", newYear, "First day of the new year"),
                PairedDay("Day after New Year's Day", newYear.AddDays(1), "Second day of the new year"),
                MondayIfWeekend("Waitangi Day", new DateTime(year, 2, 6), "Marks the signing of the Treaty of Waitangi in 1840"),
                new("Good Friday", easterSunday.AddDays(-2), "Friday before Easter Sunday"),
                new("Easter Monday", easterSunday.AddDays(1), "Day after Easter Sunday"),
                MondayIfWeekend("ANZAC Day", new DateTime(year, 4, 25), "Remembers the Australians and New Zealanders who served in wars and conflicts"),
                new("King's Birthday", FirstOnOrAfter(new DateTime(year, 6, 1), DayOfWeek.Monday), "First Monday in June"),
                new("Labour Day", FirstOnOrAfter(new DateTime(year, 10, 22), DayOfWeek.Monday), "Fourth Monday in October, for the eight-hour working day"),
                PairedDay("Christmas Day", christmas, "Celebrates the birth of Jesus Christ"),
                PairedDay("Boxing Day", christmas.AddDays(1), "Day after Christmas"),

                new("Wellington Anniversary Day", MondayNearest(new DateTime(year, 1, 22)), "Regional holiday for Wellington", IsNational: false),
                new("Auckland Anniversary Day", MondayNearest(new DateTime(year, 1, 29)), "Regional holiday for Auckland", IsNational: false),
                new("Canterbury Anniversary Day", CanterburyShowDay(year), "Regional holiday for Canterbury", IsNational: false)
            };

            if (MatarikiDates.TryGetValue(year, out var matariki))
                holidays.Add(new("Matariki", new DateTime(year, matariki.Month, matariki.Day), "Māori New Year, when the Matariki stars rise again"));

            return holidays.OrderBy(h => h.Date).ToList();
        }

        /// <summary>
        /// Counts the days of leave a request uses. Weekends and national public
        /// holidays are not working days, so they don't come off anyone's balance.
        /// </summary>
        public static int WorkingDays(DateTime start, DateTime end)
        {
            int days = 0;
            for (var day = start.Date; day <= end.Date; day = day.AddDays(1))
            {
                if (IsWorkingDay(day))
                    days++;
            }
            return days;
        }

        public static bool IsWorkingDay(DateTime day) =>
            day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && HolidayOn(day) == null;

        /// <summary>The national public holiday on this day, or null.</summary>
        public static PublicHoliday? HolidayOn(DateTime day) =>
            ForYear(day.Year).FirstOrDefault(h => h.IsNational && h.Date == day.Date);

        public static string Countdown(DateTime holiday, DateTime today)
        {
            int days = (holiday.Date - today.Date).Days;

            if (days < 0) return "Passed";
            if (days == 0) return "Today";
            if (days == 1) return "Tomorrow";
            if (days < 14) return $"In {days} days";
            if (days < 60) return $"In {days / 7} weeks";
            return $"In {days / 30} months";
        }

        // When these fall on a weekend the day off moves to the Monday after
        private static PublicHoliday MondayIfWeekend(string name, DateTime date, string description) =>
            Observed(name, date, FirstOnOrAfter(date, DayOfWeek.Monday), description);

        // Christmas/Boxing Day and the two New Year days sit side by side. A weekend day
        // moves on by two days, so Saturday goes to Monday and Sunday to Tuesday and the
        // pair never land on top of each other.
        private static PublicHoliday PairedDay(string name, DateTime date, string description) =>
            Observed(name, date, date.AddDays(2), description);

        private static PublicHoliday Observed(string name, DateTime date, DateTime movedTo, string description)
        {
            bool isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            return isWeekend
                ? new PublicHoliday($"{name} (observed)", movedTo, $"{description}. The day off moves because {date:d MMMM} is a {date.DayOfWeek}")
                : new PublicHoliday(name, date, description);
        }

        private static DateTime FirstOnOrAfter(DateTime date, DayOfWeek day) =>
            date.AddDays(((int)day - (int)date.DayOfWeek + 7) % 7);

        private static DateTime MondayNearest(DateTime date) =>
            FirstOnOrAfter(date.AddDays(-3), DayOfWeek.Monday);

        // Second Friday after the first Tuesday in November
        private static DateTime CanterburyShowDay(int year) =>
            FirstOnOrAfter(new DateTime(year, 11, 1), DayOfWeek.Tuesday).AddDays(10);

        // The usual Gregorian calendar method for Easter
        private static DateTime EasterSunday(int year)
        {
            int a = year % 19, b = year / 100, c = year % 100;
            int d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
            int h = (19 * a + b - d - g + 15) % 30;
            int i = c / 4, k = c % 4;
            int l = (32 + 2 * e + 2 * i - h - k) % 7;
            int m = (a + 11 * h + 22 * l) / 451;
            int month = (h + l - 7 * m + 114) / 31;
            int day = (h + l - 7 * m + 114) % 31 + 1;
            return new DateTime(year, month, day);
        }
    }
}
