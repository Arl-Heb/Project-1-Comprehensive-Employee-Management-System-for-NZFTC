using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using MaterialDesignThemes.Wpf;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;

namespace NZFTC_EmployeeSystem.Views
{
    // What the quick search can find: this person's pages, everyone who works here, and the news
    public partial class DashboardWindow
    {
        private void Search_Click(object sender, RoutedEventArgs e) => OpenSearch();

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Here and not in the panel, so it works wherever the keyboard is
            if (e.Key == Key.Escape && Notifications.IsOpen)
            {
                e.Handled = true;
                Notifications.GoBack();
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control && !Notifications.IsOpen)
            {
                e.Handled = true;
                OpenSearch();
            }
        }

        private void OpenSearch()
        {
            HidePopUp();

            var everything = PagesToFind().ToList();
            try
            {
                using (var db = new AppDbContext())
                {
                    everything.AddRange(db.Employees.Include(e => e.Department)
                        .Where(e => e.IsActive)
                        .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
                        .ToList()
                        .Select(e => new QuickSearch.Result("Person", PackIconKind.AccountOutline, e.FullName,
                            string.Join(", ", new[] { e.JobTitle, e.Department?.Name }.Where(part => !string.IsNullOrWhiteSpace(part))), "",
                            () => ShowPage(new PeoplePage(e.FullName), "People", "People"))));

                    everything.AddRange(db.NewsPosts
                        .OrderByDescending(n => n.PostedDate)
                        .ToList()
                        .Select(n => new QuickSearch.Result("News", PackIconKind.NewspaperVariantOutline, n.Title, n.PostedDate.ToString("d MMMM yyyy"), "",
                            NavigateToNews)));
                }
            }
            catch (Exception ex)
            {
                // The pages can still be found without the database
                ErrorLog.Write(ex);
            }

            Search.Open(everything);
        }

        // The other words are what people might type when they don't know the page's name
        private IEnumerable<QuickSearch.Result> PagesToFind()
        {
            QuickSearch.Result Page(string title, PackIconKind icon, string otherWords, RoutedEventHandler open) =>
                new("Page", icon, title, "", otherWords, () => open(this, new RoutedEventArgs()));

            yield return Page("Dashboard", PackIconKind.ViewDashboardOutline, "home start weather", Dashboard_Click);
            yield return Page("Account", PackIconKind.AccountOutline, "my profile picture avatar change password details", Account_Click);
            yield return Page("Calendar", PackIconKind.CalendarMonthOutline, "who is away month", Calendar_Click);
            yield return Page("Holidays", PackIconKind.CalendarStarOutline, "public days off closed", Holidays_Click);
            yield return Page("Expenses", PackIconKind.ReceiptTextOutline, "claims receipts money back travel", Expenses_Click);
            yield return Page("People", PackIconKind.CardAccountDetailsOutline, "staff directory phone email contacts", People_Click);
            yield return Page("News", PackIconKind.NewspaperVariantOutline, "posts announcements", News_Click);

            if (_currentUser.Role == "Employee")
            {
                yield return Page("Leave", PackIconKind.BagSuitcaseOutline, "time off annual sick holiday request days left", Leave_Click);
                yield return Page("My Pay", PackIconKind.CashMultiple, "payslips wages salary tax money", MyPay_Click);
                yield return Page("My Training", PackIconKind.SchoolOutline, "courses learning", MyTraining_Click);
                yield return Page("Grievance", PackIconKind.CommentAlertOutline, "complaints problem report", Grievance_Click);
            }

            if (_currentUser.Role is "Admin" or "Workplace Trainer")
            {
                yield return Page("Employee Management", PackIconKind.AccountGroupOutline, "staff add edit training sign off", ManageEmployees_Click);
                yield return Page("Departments", PackIconKind.OfficeBuildingOutline, "teams", Departments_Click);
            }

            if (_currentUser.Role == "Admin")
            {
                yield return Page("Leave Management", PackIconKind.CalendarCheckOutline, "time off requests approve annual sick holiday", LeaveManagement_Click);
                yield return Page("Payroll", PackIconKind.CashMultiple, "payslips wages salary tax money", Payroll_Click);
                yield return Page("Grievances", PackIconKind.CommentAlertOutline, "complaints problems", Grievances_Click);
                yield return Page("Reports", PackIconKind.ChartBar, "charts figures totals year", Reports_Click);
                yield return Page("Activity Log", PackIconKind.History, "history changes who audit", ActivityLog_Click);
                yield return Page("Backups", PackIconKind.DatabaseOutline, "restore copy database undo go back", Backups_Click);
            }

            yield return Page("About/Contact", PackIconKind.InformationOutline, "help support phone address", AboutContact_Click);
            yield return Page("Sign Out", PackIconKind.Logout, "log out leave switch user", Logout_Click);
        }
    }
}
