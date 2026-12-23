using System;
using System.Windows;
using System.Windows.Threading;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// Splash screen that displays for 3 seconds before the login window appears
    /// Shows the logo drawing itself with a loading animation
    /// </summary>
    public partial class SplashScreen : Window
    {
        // Timer to control how long the splash screen displays
        private readonly DispatcherTimer _timer;

        public SplashScreen()
        {
            InitializeComponent();

            // Create a timer that will close this window after 3 seconds
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(3) // Display for 3 seconds
            };

            // When timer completes, close splash and show login
            _timer.Tick += Timer_Tick;

            // Start the timer when the window loads
            this.Loaded += SplashScreen_Loaded;
        }

        /// <summary>
        /// Start the timer when the splash screen finishes loading
        /// </summary>
        private void SplashScreen_Loaded(object sender, RoutedEventArgs e)
        {
            _timer.Start();
        }

        /// <summary>
        /// When timer completes, close splash screen and open login window
        /// </summary>
        private void Timer_Tick(object? sender, EventArgs e)
        {
            // Stop the timer
            _timer.Stop();

            // Create and show the login window
            var loginWindow = new LoginWindow();
            loginWindow.Show();

            // Close the splash screen
            this.Close();
        }
    }
}
