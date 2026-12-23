using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;

namespace NZFTC_EmployeeSystem
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Show dates and money the New Zealand way whatever the computer is set to
            var newZealand = new CultureInfo("en-NZ");
            CultureInfo.DefaultThreadCurrentCulture = newZealand;
            CultureInfo.CurrentCulture = newZealand;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("en-NZ")));

            // Initialize database silently in the background
            InitializeDatabase();
        }

        /// <summary>
        /// Initialize the database when the application starts
        /// Creates tables and seeds data if database doesn't exist
        /// Runs silently without showing any messages
        /// </summary>
        private void InitializeDatabase()
        {
            BackUpDatabase();

            try
            {
                PrepareDatabase();
            }
            catch (System.Exception ex)
            {
                // Only show error if database initialization fails
                MessageBox.Show(
                    $"Failed to initialize database:\n{ErrorLog.Write(ex)}",
                    "Database Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                Application.Current.Shutdown();
            }
        }

        public static void PrepareDatabase()
        {
            using (var db = new AppDbContext())
            {
                // Create database and seed data if it doesn't exist
                // This runs silently - no console output or message boxes
                db.Database.EnsureCreated();
                NewTables.AddMissing(db);
                HolidayTopUp.Run(db, System.DateTime.Today);
            }
        }

        // Before anything else touches it. The app still works if this can't be done
        private static void BackUpDatabase()
        {
            try
            {
                new Backups(AppDbContext.DatabasePath).MakeDaily(System.DateTime.Now);
            }
            catch (System.Exception ex)
            {
                ErrorLog.Write(ex);
            }
        }
    }
}