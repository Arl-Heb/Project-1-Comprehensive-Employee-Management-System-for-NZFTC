using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>Lists the copies of the database, and puts one back. Admins only.</summary>
    public partial class BackupsPage : Page
    {
        private readonly Backups _backups = new Backups(AppDbContext.DatabasePath);
        private readonly User _currentUser;

        public BackupsPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;

            if (_currentUser.Role == "Admin")
                LoadBackups();
        }

        private void LoadBackups()
        {
            try
            {
                var rows = _backups.All().Select(b => new BackupRow(b)).ToList();
                BackupGrid.ItemsSource = rows;
                LastText.Text = rows.Count switch
                {
                    0 => "There are no backups yet.",
                    1 => "There is 1 backup.",
                    _ => $"There are {rows.Count} backups."
                };
            }
            catch (Exception ex)
            {
                ShowError("listing the backups", ex);
            }
        }

        private void BackUp_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _backups.MakeByHand(DateTime.Now);
                Log("Made a backup");
            }
            catch (Exception ex)
            {
                ShowError("making the backup", ex);
                return;
            }

            LoadBackups();
            MessageBox.Show("Everything has been backed up.", "Backup Made", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void SaveCopy_Click(object sender, RoutedEventArgs e)
        {
            if (Selected() is not Backups.Backup backup)
                return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"NZFTC-{Path.GetFileName(backup.Path)}",
                DefaultExt = ".db",
                Filter = "Database (*.db)|*.db"
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                File.Copy(backup.Path, dialog.FileName, overwrite: true);
                Log("Saved a copy of a backup");
                MessageBox.Show(
                    $"Saved to:\n{dialog.FileName}\n\nIt has everyone's pay and personal details in it, so keep it somewhere safe.",
                    "Copy Saved",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                ShowError("saving the copy", ex);
            }
        }

        private void GoBack_Click(object sender, RoutedEventArgs e)
        {
            if (Selected() is not Backups.Backup backup)
                return;

            string when = new BackupRow(backup).When;
            var answer = MessageBox.Show(
                $"Go back to the backup from {when}?\n\n" +
                "Everything added or changed since then will go: leave, pay, claims, staff and passwords.\n\n" +
                "What you have now is backed up first, so you can undo this. You'll need to sign in again.",
                "Go Back to a Backup",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                _backups.GoBackTo(backup, DateTime.Now);

                // An older backup can be missing tables that were added after it was made
                App.PrepareDatabase();
                Log($"Went back to the backup from {when}");
            }
            catch (InvalidDataException ex)
            {
                MessageBox.Show($"{ex.Message}\n\nNothing was changed.", "Backup Can't Be Used", MessageBoxButton.OK, MessageBoxImage.Warning);
                LoadBackups();
                return;
            }
            catch (Exception ex)
            {
                ShowError("going back to the backup", ex);
                return;
            }

            MessageBox.Show($"Everything is back to how it was on {when}.\n\nPlease sign in again.", "All Done", MessageBoxButton.OK, MessageBoxImage.Information);
            (Window.GetWindow(this) as DashboardWindow)?.SignOut();
        }

        private Backups.Backup? Selected()
        {
            if (BackupGrid.SelectedItem is BackupRow row)
                return row.Backup;

            MessageBox.Show("Please select a backup from the table first.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            return null;
        }

        private void Log(string what)
        {
            using (var db = new AppDbContext())
            {
                db.ActivityLog.Add(new ActivityEntry { Who = _currentUser.Employee?.FullName ?? _currentUser.Username, Area = "Backups", What = what });
                db.SaveChanges();
            }
        }

        private static void ShowError(string doing, Exception ex) =>
            MessageBox.Show($"Error {doing}: {ErrorLog.Write(ex)}", "Backup Error", MessageBoxButton.OK, MessageBoxImage.Error);

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "What gets backed up:\n" +
                "- Staff, accounts, leave, pay, claims, training, grievances, news and the activity log\n" +
                "- Receipts and profile pictures are separate files, so they aren't in it\n\n" +
                "The backups:\n" +
                $"- One is made the first time the app opens each day. The last {Backups.KeepDaily} are kept\n" +
                "- 'Back up now' makes one straight away, which is a good idea before a big change\n" +
                "- They are in the Backups folder beside the database. 'Save a copy' puts one somewhere else, in case this computer breaks\n\n" +
                "Going back:\n" +
                "- 'Go back to this one' replaces everything with what is in the backup\n" +
                "- What you had is kept as 'Before going back', so you can go back to that as well",
                "Backups Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        public class BackupRow
        {
            public BackupRow(Backups.Backup backup) => Backup = backup;

            public Backups.Backup Backup { get; }

            // Daily ones only have a date in their name
            public string When => Backup.Made.TimeOfDay == TimeSpan.Zero
                ? Backup.Made.ToString("dddd d MMMM yyyy")
                : Backup.Made.ToString("dddd d MMMM yyyy, h:mm tt");
        }
    }
}
