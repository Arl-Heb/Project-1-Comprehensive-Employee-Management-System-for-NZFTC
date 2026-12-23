using System;
using System.Collections.Generic;
using System.Linq;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Works out which days a month's page on the calendar shows.</summary>
    public static class CalendarMonth
    {
        /// <summary>Whole weeks from Monday to Sunday that cover the month.</summary>
        public static List<DateTime> Days(DateTime month)
        {
            var first = new DateTime(month.Year, month.Month, 1);
            var start = first.AddDays(-(((int)first.DayOfWeek + 6) % 7));

            int lead = (first - start).Days;
            int weeks = (lead + DateTime.DaysInMonth(month.Year, month.Month) + 6) / 7;

            return Enumerable.Range(0, weeks * 7).Select(i => start.AddDays(i)).ToList();
        }
    }
}
