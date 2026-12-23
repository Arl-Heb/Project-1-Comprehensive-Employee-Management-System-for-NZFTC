using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// Pay, leave, expenses, departments and training in charts. Admins only.
    /// The sums are in ReportFigures.
    /// </summary>
    public partial class ReportsPage : Page
    {
        private List<Payslip> _payslips = new List<Payslip>();
        private List<LeaveRequest> _leave = new List<LeaveRequest>();
        private List<ExpenseClaim> _claims = new List<ExpenseClaim>();

        private List<Bar> _departments = new List<Bar>();
        private List<Bar> _training = new List<Bar>();
        private ReportFigures? _figures;

        public ReportsPage(User currentUser)
        {
            InitializeComponent();

            if (currentUser.Role == "Admin")
                LoadReport();
        }

        private void LoadReport()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    _payslips = db.Payslips.ToList();
                    _leave = db.LeaveRequests.ToList();
                    _claims = db.ExpenseClaims.ToList();

                    PeopleText.Text = db.Employees.Count(e => e.IsActive).ToString();

                    var departments = db.Departments
                        .Select(d => new { d.Name, People = db.Employees.Count(e => e.DepartmentId == d.Id && e.IsActive) })
                        .ToList();
                    _departments = MakeBars(
                        departments.Where(d => d.People > 0).OrderByDescending(d => d.People).Select(d => new Figure(d.Name, d.People)),
                        people => people == 1 ? "1 person" : $"{people} people");

                    _training = db.Trainings
                        .Where(t => t.Employee!.IsActive)
                        .GroupBy(t => t.TrainingType)
                        .Select(g => new { Name = g.Key, Total = g.Count(), Done = g.Count(t => t.Status == "Completed") })
                        .OrderBy(t => t.Name)
                        .ToList()
                        .Select(t => new Bar(t.Name, (double)t.Done / t.Total, $"{t.Done} of {t.Total} people"))
                        .ToList();
                }

                DepartmentBars.ItemsSource = _departments;
                ShowBars(TrainingBars, NoTrainingText, _training);

                // Every year there is something to show for, newest first
                YearCombo.ItemsSource = _payslips.Select(p => p.PayPeriodEnd.Year)
                    .Concat(_leave.Where(l => l.Status == "Approved").Select(l => l.StartDate.Year))
                    .Concat(_claims.Select(c => c.SpentOn.Year))
                    .Append(DateTime.Today.Year)
                    .Distinct()
                    .OrderByDescending(year => year)
                    .ToList();
                YearCombo.SelectedItem = DateTime.Today.Year;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading reports: {ErrorLog.Write(ex)}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void YearCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (YearCombo.SelectedItem is not int year)
                return;

            _figures = new ReportFigures(year, _payslips, _leave, _claims);

            TotalPayText.Text = _figures.TotalPay.ToString("C0");
            TotalExpensesText.Text = _figures.TotalExpenses.ToString("C0");
            TotalLeaveText.Text = _figures.TotalLeaveDays.ToString("0");

            ShowPay(_figures);
            ShowBars(LeaveBars, NoLeaveText, MakeBars(_figures.LeaveByType, days => days == 1 ? "1 day" : $"{days} days"));
            ShowBars(ExpenseBars, NoExpensesText, MakeBars(_figures.ExpensesByCategory, dollars => dollars.ToString("C")));
        }

        private void ShowPay(ReportFigures figures)
        {
            decimal top = ReportFigures.RoundUp(figures.PayByMonth.Max(m => m.Value));
            AxisTopText.Text = top.ToString("C0");
            AxisMiddleText.Text = (top / 2).ToString("C0");

            var months = figures.PayByMonth
                .Select(m => new Month(m.Name, (double)(m.Value / top), $"{m.Name} {figures.Year}: {m.Value:C}"))
                .ToList();
            MonthBars.ItemsSource = months;
            MonthNames.ItemsSource = months;
            NoPayText.Visibility = figures.TotalPay == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static void ShowBars(ItemsControl chart, TextBlock emptyNote, List<Bar> bars)
        {
            chart.ItemsSource = bars;
            emptyNote.Visibility = bars.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // The biggest bar fills the row and the others are measured against it
        private static List<Bar> MakeBars(IEnumerable<Figure> figures, Func<decimal, string> inWords)
        {
            var all = figures.ToList();
            decimal biggest = all.Select(f => f.Value).DefaultIfEmpty(1).Max();
            return all.Select(f => new Bar(f.Name, (double)(f.Value / biggest), inWords(f.Value))).ToList();
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (_figures == null)
                return;

            var rows = new List<string[]> { new[] { "Report", "Name", "Amount" } };
            rows.AddRange(_figures.PayByMonth.Select(m => new[] { "Pay before tax", $"{m.Name} {_figures.Year}", m.Value.ToString("0.00") }));
            rows.AddRange(_figures.LeaveByType.Select(l => new[] { "Days of leave", l.Name, l.Value.ToString("0") }));
            rows.AddRange(_figures.ExpensesByCategory.Select(c => new[] { "Expenses approved", c.Name, c.Value.ToString("0.00") }));
            rows.AddRange(_departments.Select(d => new[] { "People in each department now", d.Name, d.Words }));
            rows.AddRange(_training.Select(t => new[] { "Training finished so far", t.Name, t.Words }));

            CsvExport.Save($"Report_{_figures.Year}", rows);
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "What the numbers count:\n" +
                "- Pay is from payslips, before tax, in the month each week ends\n" +
                "- Leave is approved leave, without weekends and public holidays\n" +
                "- Expenses are approved claims, by the date the money was spent\n" +
                "- Departments and training are how things stand today, whichever year is picked\n\n" +
                "Pay only includes payslips that have been made, so a month can look low until the Payroll page has caught up.\n\n" +
                "'Export to CSV' saves the numbers for the year you're looking at.",
                "Reports Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        /// <summary>One row of a bar chart. Share is how full the bar is, from 0 to 1.</summary>
        public record Bar(string Name, double Share, string Words);

        /// <summary>One month of the pay chart. The two heights split its column into empty space and bar.</summary>
        public record Month(string Name, double Share, string Words)
        {
            public string ShortName => Name[..3];
            public GridLength Above => new GridLength(1 - Share, GridUnitType.Star);
            public GridLength Bar => new GridLength(Share, GridUnitType.Star);
        }
    }
}
