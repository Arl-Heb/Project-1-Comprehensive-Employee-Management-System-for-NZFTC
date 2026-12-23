using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    // The picture in the middle of the dashboard. Admins see who is away soon,
    // trainers see how training is going and employees see the leave they have left.
    public partial class DashboardHomePage
    {
        private const int DaysShown = 15;   // three working weeks
        private const int PeopleShown = 6;

        private void LoadChart()
        {
            if (_currentUser.Role == "Admin")
                ShowWhoIsAway();
            else if (_currentUser.Role == "Workplace Trainer")
                ShowTrainingProgress();
            else
                ShowMyLeaveLeft();
        }

        #region Who's away (Admin)

        private void ShowWhoIsAway()
        {
            ChartTitle.Text = "Who's away";
            AddKey("Approved", "Blue");
            AddKey("Waiting for approval", "WaitingWash", "Waiting");
            AddKey("Public holiday", "QuietWash");

            var days = WeekdaysFrom(DateTime.Today, DaysShown);
            var lastDay = days[^1];

            var leave = _dbContext.LeaveRequests
                .Include(l => l.Employee)
                .Where(l => (l.Status == "Approved" || l.Status == "Pending") &&
                            l.EndDate >= DateTime.Today && l.StartDate <= lastDay)
                .OrderBy(l => l.StartDate)
                .ToList()
                .Where(l => days.Any(d => d >= l.StartDate.Date && d <= l.EndDate.Date))
                .ToList();

            var people = leave.GroupBy(l => l.EmployeeId).ToList();
            if (people.Count == 0)
            {
                ShowChartNote("Nobody has leave booked in the next three weeks.");
                return;
            }

            ChartArea.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            foreach (var _ in days)
                ChartArea.ColumnDefinitions.Add(new ColumnDefinition());

            int rows = Math.Min(people.Count, PeopleShown);
            ChartArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) });
            for (int i = 0; i < rows; i++)
                ChartArea.RowDefinitions.Add(new RowDefinition { Height = new GridLength(38) });

            for (int i = 0; i < days.Count; i++)
                AddDayColumn(days[i], i, rows, isWeekStart: i > 0 && days[i].DayOfWeek == DayOfWeek.Monday);

            for (int i = 0; i < rows; i++)
            {
                AddRowName(people[i].First().Employee?.FullName ?? "Unknown", i + 1);
                foreach (var request in people[i])
                    AddLeaveBar(request, days, i + 1);
            }

            if (people.Count > PeopleShown)
            {
                ChartArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                var more = Text($"and {people.Count - PeopleShown} more in Leave Management", 13, "InkSoft");
                Place(more, rows + 1, 0, DaysShown + 1);
            }
        }

        private static List<DateTime> WeekdaysFrom(DateTime start, int count)
        {
            var days = new List<DateTime>();
            for (var day = start; days.Count < count; day = day.AddDays(1))
            {
                if (day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday))
                    days.Add(day);
            }
            return days;
        }

        private void AddDayColumn(DateTime day, int index, int rows, bool isWeekStart)
        {
            var holiday = WorkCalendar.HolidayOn(day);

            // Background for the whole column, with a line where a new week starts
            var column = new Border
            {
                Background = holiday != null ? Colour("QuietWash") : Brushes.Transparent,
                BorderBrush = Colour("Line"),
                BorderThickness = new Thickness(isWeekStart ? 1 : 0, 0, 0, 0),
                ToolTip = holiday != null ? $"{holiday.Name}, {holiday.Date:dddd d MMMM}" : null
            };
            Place(column, 0, index + 1);
            Grid.SetRowSpan(column, rows + 1);

            bool isToday = day == DateTime.Today;
            var heading = new StackPanel { IsHitTestVisible = false };
            var name = Text(day.ToString("ddd"), 12, "InkSoft");
            var number = Text(day.Day.ToString(), 14, isToday ? "Blue" : "Ink");
            number.FontWeight = isToday ? FontWeights.Bold : FontWeights.SemiBold;
            name.HorizontalAlignment = number.HorizontalAlignment = HorizontalAlignment.Center;
            heading.Children.Add(name);
            heading.Children.Add(number);
            Place(heading, 0, index + 1);
        }

        private void AddRowName(string name, int row)
        {
            var label = Text(name, 14, "Ink");
            label.VerticalAlignment = VerticalAlignment.Center;
            label.TextTrimming = TextTrimming.CharacterEllipsis;
            label.Margin = new Thickness(0, 0, 10, 0);
            Place(label, row, 0);
        }

        private void AddLeaveBar(LeaveRequest request, List<DateTime> days, int row)
        {
            int first = days.FindIndex(d => d >= request.StartDate.Date);
            int last = days.FindLastIndex(d => d <= request.EndDate.Date);
            bool isApproved = request.Status == "Approved";

            var bar = new Border
            {
                Height = 20,
                CornerRadius = new CornerRadius(4),
                Margin = new Thickness(2, 0, 2, 0),
                Background = Colour(isApproved ? "Blue" : "WaitingWash"),
                BorderBrush = Colour(isApproved ? "Blue" : "Waiting"),
                BorderThickness = new Thickness(1),
                ToolTip = $"{request.Employee?.FullName}: {request.LeaveType}\n" +
                          $"{request.StartDate:ddd d MMM} to {request.EndDate:ddd d MMM}\n" +
                          (isApproved ? "Approved" : "Waiting for approval")
            };
            Place(bar, row, first + 1, last - first + 1);
        }

        #endregion

        #region Training progress (Workplace Trainer)

        private void ShowTrainingProgress()
        {
            ChartTitle.Text = "Training completed";

            var courses = _dbContext.Trainings
                .Where(t => t.Employee!.IsActive)
                .GroupBy(t => t.TrainingType)
                .Select(g => new { Name = g.Key, Total = g.Count(), Done = g.Count(t => t.Status == "Completed") })
                .OrderBy(c => c.Name)
                .ToList();

            if (courses.Count == 0)
            {
                ShowChartNote("No training has been assigned yet.");
                return;
            }

            foreach (var course in courses)
                AddMeter(course.Name, course.Done, course.Total, $"{course.Done} of {course.Total} people");
        }

        #endregion

        #region My leave left (Employee)

        private void ShowMyLeaveLeft()
        {
            ChartTitle.Text = "My leave left";

            var employee = _dbContext.Employees.Find(_currentUser.EmployeeId);
            if (employee == null)
            {
                ShowChartNote("There is no employee record for this account.");
                return;
            }

            AddMeter("Annual leave", employee.AnnualLeaveBalance, 20, $"{employee.AnnualLeaveBalance} days");
            AddMeter("Sick leave", employee.SickLeaveBalance, 10, $"{employee.SickLeaveBalance} days");

            var next = _dbContext.LeaveRequests
                .Where(l => l.EmployeeId == employee.Id && l.Status == "Approved" && l.StartDate >= DateTime.Today)
                .OrderBy(l => l.StartDate)
                .FirstOrDefault();

            string note = next == null
                ? "You have no approved leave coming up."
                : $"Next approved: {next.LeaveType.ToLower()}, {next.StartDate:d MMMM} to {next.EndDate:d MMMM}.";
            AddChartRow(Text(note, 14, "InkSoft"));
        }

        #endregion

        #region Drawing helpers

        // A name, a bar filled as far as the value goes, and the value in words
        private void AddMeter(string name, int value, int full, string valueText)
        {
            double share = full == 0 ? 0 : Math.Clamp((double)value / full, 0, 1);

            var bar = new Grid { Height = 12, Margin = new Thickness(0, 7, 0, 18) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(share, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1 - share, GridUnitType.Star) });

            var track = new Border { Background = Colour("QuietWash"), CornerRadius = new CornerRadius(4) };
            Grid.SetColumnSpan(track, 2);
            bar.Children.Add(track);
            bar.Children.Add(new Border { Background = Colour("Blue"), CornerRadius = new CornerRadius(4) });

            var words = new Grid();
            var label = Text(name, 14, "Ink");
            label.FontWeight = FontWeights.SemiBold;
            words.Children.Add(label);
            var amount = Text(valueText, 14, "InkSoft");
            amount.HorizontalAlignment = HorizontalAlignment.Right;
            words.Children.Add(amount);

            var both = new StackPanel();
            both.Children.Add(words);
            both.Children.Add(bar);
            AddChartRow(both);
        }

        private void AddChartRow(UIElement element)
        {
            ChartArea.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(element, ChartArea.RowDefinitions.Count - 1);
            ChartArea.Children.Add(element);
        }

        private void AddKey(string label, string fill, string? edge = null)
        {
            ChartKey.Children.Add(new Border
            {
                Width = 14,
                Height = 14,
                CornerRadius = new CornerRadius(3),
                Background = Colour(fill),
                BorderBrush = Colour(edge ?? fill),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(18, 0, 7, 0)
            });
            ChartKey.Children.Add(Text(label, 13, "InkSoft"));
        }

        private void ShowChartNote(string text)
        {
            ChartKey.Children.Clear();
            var note = Text(text, 15, "InkSoft");
            note.VerticalAlignment = VerticalAlignment.Center;
            note.HorizontalAlignment = HorizontalAlignment.Center;
            note.Margin = new Thickness(0, 30, 0, 30);
            ChartArea.Children.Add(note);
        }

        private void Place(UIElement element, int row, int column, int columnSpan = 1)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            Grid.SetColumnSpan(element, columnSpan);
            ChartArea.Children.Add(element);
        }

        private TextBlock Text(string text, double size, string colour) =>
            new TextBlock { Text = text, FontSize = size, Foreground = Colour(colour) };

        private Brush Colour(string name) => (Brush)FindResource(name);

        #endregion
    }
}
