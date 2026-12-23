using System;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Says how long ago something happened, the way a person would.</summary>
    public static class TimeAgo
    {
        public static string InWords(DateTime then, DateTime now)
        {
            var gap = now - then;

            if (gap.TotalMinutes < 1) return "Just now";
            if (gap.TotalMinutes < 60) return Count((int)gap.TotalMinutes, "minute");
            if (then.Date == now.Date) return Count((int)gap.TotalHours, "hour");
            if (then.Date == now.Date.AddDays(-1)) return $"Yesterday at {then:h:mm tt}";
            return then.ToString("d MMMM yyyy");
        }

        private static string Count(int number, string unit) =>
            number == 1 ? $"1 {unit} ago" : $"{number} {unit}s ago";
    }
}
