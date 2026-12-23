using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// A month at a time, with public holidays, company days and who is away.
    /// Admins see the kind of leave and requests still waiting. Everyone else only
    /// sees that a person is away, because sick leave is nobody else's business.
    /// </summary>
    public partial class CalendarPage : Page
    {
        private const int BarsPerDay = 3;

        private readonly User _currentUser;
        private DateTime _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        public CalendarPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            ShowMonth(pick: DateTime.Today);
        }

        private bool IsAdmin => _currentUser.Role == "Admin";

        private void ShowMonth(DateTime pick)
        {
            MonthText.Text = _month.ToString("MMMM yyyy");

            var dates = CalendarMonth.Days(_month);
            var first = dates[0];
            var last = dates[^1];

            try
            {
                using (var db = new AppDbContext())
                {
                    var holidays = db.Holidays
                        .Where(h => h.Date >= first && h.Date <= last)
                        .ToList();

                    // The Holidays page is only filled as far as next year. Work out the rest
                    if (last.Year > DateTime.Today.Year + 1)
                    {
                        holidays.AddRange(WorkCalendar.ForYear(last.Year)
                            .Where(h => h.IsNational && h.Date >= first && h.Date <= last)
                            .Where(h => !holidays.Any(saved => saved.Date.Date == h.Date))
                            .Select(h => new Holiday { Name = h.Name, Date = h.Date, Description = h.Description })
                            .ToList());
                    }

                    var leave = db.LeaveRequests
                        .Include(l => l.Employee)
                        .Where(l => l.StartDate <= last && l.EndDate >= first &&
                                    (l.Status == "Approved" || l.Status == "Pending"))
                        .OrderBy(l => l.StartDate)
                        .ToList()
                        .Where(l => l.Status == "Approved" || IsAdmin || IsMine(l))
                        .ToList();

                    var days = dates.Select(d => MakeDay(d, holidays, leave)).ToList();
                    DayList.ItemsSource = days;
                    DayList.SelectedItem = days.FirstOrDefault(d => d.Date == pick.Date) ?? days.First(d => d.IsInMonth);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading the calendar: {ErrorLog.Write(ex)}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool IsMine(LeaveRequest leave) => leave.EmployeeId == _currentUser.EmployeeId;

        private CalendarDay MakeDay(DateTime date, List<Holiday> holidays, List<LeaveRequest> leave)
        {
            // Leave doesn't use up weekends or public holidays, so nobody is shown away on them
            var away = WorkCalendar.IsWorkingDay(date)
                ? leave.Where(l => date >= l.StartDate.Date && date <= l.EndDate.Date).Select(MakeAway).ToList()
                : new List<AwayPerson>();

            return new CalendarDay(date, date.Month == _month.Month, holidays.Where(h => h.Date.Date == date).ToList(), away);
        }

        private AwayPerson MakeAway(LeaveRequest leave)
        {
            bool isPending = leave.Status == "Pending";
            string dates = leave.StartDate.Date == leave.EndDate.Date
                ? $"{leave.StartDate:ddd d MMM}"
                : $"{leave.StartDate:ddd d MMM} to {leave.EndDate:ddd d MMM}";

            string what = IsAdmin || IsMine(leave) ? leave.LeaveType : "Away";
            string waiting = isPending ? "\nWaiting for approval" : "";

            return new AwayPerson(leave.Employee?.FullName ?? "Unknown", $"{what}, {dates}{waiting}", isPending);
        }

        private void DayList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DayList.SelectedItem is not CalendarDay day)
                return;

            PickedDayText.Text = day.Date.ToString("dddd d MMMM");
            AwayList.ItemsSource = day.Away;

            if (day.HasHoliday)
                PickedNoteText.Text = string.Join("\n\n", day.Holidays.Select(h => $"{h.Name}\n{h.Description}"));
            else if (day.Away.Count > 0)
                PickedNoteText.Text = day.Away.Count == 1 ? "1 person away" : $"{day.Away.Count} people away";
            else
                PickedNoteText.Text = day.IsDayOff ? "Weekend" : "Nobody is away.";
        }

        private void PreviousMonth_Click(object sender, RoutedEventArgs e) => MoveTo(_month.AddMonths(-1));

        private void NextMonth_Click(object sender, RoutedEventArgs e) => MoveTo(_month.AddMonths(1));

        private void Today_Click(object sender, RoutedEventArgs e) => MoveTo(DateTime.Today);

        private void MoveTo(DateTime date)
        {
            _month = new DateTime(date.Year, date.Month, 1);
            ShowMonth(pick: _month.Year == DateTime.Today.Year && _month.Month == DateTime.Today.Month ? DateTime.Today : _month);
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Finding your way around:\n" +
                "- The arrows go back or forward a month\n" +
                "- Click a day to see its details on the right\n\n" +
                "What the colours mean:\n" +
                "- Blue bar: approved leave\n" +
                "- Yellow bar: leave waiting for approval\n" +
                "- Light blue day: a holiday or company day\n\n" +
                (IsAdmin
                    ? "Only admins see what kind of leave someone is on. Everyone else just sees that they are away."
                    : "You can see when people are away, but not why. Only you and the admins can see what kind of leave you're on."),
                "Calendar Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        /// <summary>One square of the calendar.</summary>
        public record CalendarDay(DateTime Date, bool IsInMonth, List<Holiday> Holidays, List<AwayPerson> Away)
        {
            public bool IsToday => Date == DateTime.Today;
            public bool IsDayOff => Date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
            public bool HasHoliday => Holidays.Count > 0;
            public string HolidayName => string.Join(", ", Holidays.Select(h => h.Name));

            // When there are too many to fit, the last space says how many more there are
            public List<AwayPerson> FirstAway => HasMore ? Away.Take(BarsPerDay - 1).ToList() : Away;
            public bool HasMore => Away.Count > BarsPerDay;
            public string MoreText => $"and {Away.Count - BarsPerDay + 1} more";

            public string SpokenName => $"{Date:dddd d MMMM} {HolidayName}" + (Away.Count > 0 ? $" {Away.Count} away" : "");
        }

        public record AwayPerson(string FullName, string Detail, bool IsPending);
    }
}
