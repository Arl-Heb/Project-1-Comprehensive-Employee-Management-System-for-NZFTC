using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>Shows the lines ActivityRecorder has written. Admins only.</summary>
    public partial class ActivityLogPage : Page
    {
        private const string Everything = "Everything";

        private List<ActivityEntry> _entries = new List<ActivityEntry>();

        public ActivityLogPage(User currentUser)
        {
            InitializeComponent();

            if (currentUser.Role == "Admin")
                LoadLog();
        }

        private void LoadLog()
        {
            try
            {
                using (var db = new AppDbContext())
                    _entries = db.ActivityLog.OrderByDescending(a => a.Id).ToList();

                AreaFilter.ItemsSource = _entries.Select(a => a.Area).Distinct().OrderBy(a => a).Prepend(Everything).ToList();
                AreaFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading the activity log: {ErrorLog.Write(ex)}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            string search = SearchTextBox.Text.Trim();
            string? area = AreaFilter.SelectedItem as string;

            var found = _entries
                .Where(a => area == null || area == Everything || a.Area == area)
                .Where(a => a.Who.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                            a.What.Contains(search, StringComparison.CurrentCultureIgnoreCase))
                .ToList();

            ActivityGrid.ItemsSource = found;
            CountText.Text = found.Count == 1 ? "1 line" : $"{found.Count:N0} lines";
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            var shown = (ActivityGrid.ItemsSource as List<ActivityEntry>) ?? new List<ActivityEntry>();
            if (shown.Count == 0)
            {
                MessageBox.Show("There is nothing to export.", "No Data", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CsvExport.Save("ActivityLog", shown
                .Select(a => new[] { a.When.ToString("dd/MM/yyyy HH:mm"), a.Who, a.Area, a.What })
                .Prepend(new[] { "When", "Who", "Where", "What" }));
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "What is in the log:\n" +
                "- Sign-ins, and changes to staff, leave, pay, expenses, training, holidays, departments and news\n" +
                "- For staff records it says which details changed, like 'salary', but not the old or new amount\n" +
                "- For grievances it only says there was one, not what it was about\n\n" +
                "Finding something:\n" +
                "- Search for a name or a word, or pick one part of the system\n" +
                "- 'Export to CSV' saves the lines you can see",
                "Activity Log Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
