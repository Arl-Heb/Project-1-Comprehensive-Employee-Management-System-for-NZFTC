using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// The staff directory. Everyone can see it, so it only has work details:
    /// no salaries, leave balances or reasons for being away.
    /// </summary>
    public partial class PeoplePage : Page
    {
        private const string EveryDepartment = "All departments";
        private const double SmallestCard = 300;

        private List<Person> _people = new List<Person>();

        public PeoplePage(string searchFor = "")
        {
            InitializeComponent();
            LoadPeople();
            SearchTextBox.Text = searchFor;
        }

        private void LoadPeople()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    // Who is on approved leave today, and the last day of it
                    var awayUntil = WorkCalendar.IsWorkingDay(DateTime.Today)
                        ? db.LeaveRequests
                            .Where(l => l.Status == "Approved" && l.StartDate <= DateTime.Today && l.EndDate >= DateTime.Today)
                            .ToList()
                            .GroupBy(l => l.EmployeeId)
                            .ToDictionary(l => l.Key, l => l.Max(request => request.EndDate))
                        : new Dictionary<int, DateTime>();

                    _people = db.Employees
                        .Include(e => e.Department)
                        .Where(e => e.IsActive)
                        .OrderBy(e => e.FirstName).ThenBy(e => e.LastName)
                        .ToList()
                        .Select(e => new Person(
                            e.FullName,
                            e.JobTitle,
                            e.Department?.Name ?? "",
                            e.Email,
                            e.PhoneNumber,
                            $"Here since {e.HireDate:MMMM yyyy}",
                            awayUntil.TryGetValue(e.Id, out var end) ? AwayWords(end) : null,
                            ProfilePictures.Load(e.ProfilePicturePath, width: 112)))
                        .ToList();
                }

                DepartmentFilter.ItemsSource = _people.Select(p => p.Department).Distinct().OrderBy(d => d).Prepend(EveryDepartment).ToList();
                DepartmentFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading people: {ErrorLog.Write(ex)}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private static string AwayWords(DateTime lastDay) =>
            lastDay.Date == DateTime.Today ? "Away today" : $"Away until {lastDay:dddd d MMMM}";

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            string search = SearchTextBox.Text.Trim();
            string? department = DepartmentFilter.SelectedItem as string;

            var found = _people
                .Where(p => department == null || department == EveryDepartment || p.Department == department)
                .Where(p => p.FullName.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                            p.JobTitle.Contains(search, StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            PeopleList.ItemsSource = found;
            CountText.Text = found.Count == 1 ? "1 person" : $"{found.Count} people";
            NobodyText.Visibility = found.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        // As many cards side by side as there is room for. The panel reads this from Tag
        private void PeopleList_SizeChanged(object sender, SizeChangedEventArgs e) =>
            PeopleList.Tag = Math.Clamp((int)(e.NewSize.Width / SmallestCard), 1, 5);

        private async void Copy_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: Person person } button || button.Content is not string text || text == "Copied")
                return;

            try
            {
                Clipboard.SetText(text);
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                // Another program is using the clipboard, so say nothing was copied by changing nothing
                return;
            }

            // Say so where they're looking, then put the address back
            button.SetCurrentValue(ContentProperty, "Copied");
            await Task.Delay(1200);
            button.SetCurrentValue(ContentProperty, text);
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Finding someone:\n" +
                "- Type part of a name or job title in the search box\n" +
                "- Pick a department to only see the people in it\n\n" +
                "Getting in touch:\n" +
                "- Click an email address or phone number to copy it\n\n" +
                "To change your own details, ask an admin. You can change your picture on the Account page.",
                "People Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        public record Person(string FullName, string JobTitle, string Department, string Email, string Phone,
            string SinceText, string? AwayText, BitmapImage? Picture);
    }
}
