using System.Linq;
using System.Windows;
using System.Windows.Input;
using NZFTC_EmployeeSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// This is the login window - the first screen users see
    /// It checks username and password against the database
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly LoginThrottle _throttle = new LoginThrottle();

        public LoginWindow()
        {
            InitializeComponent();

            // Add Enter key support for login
            UserNameBox.KeyDown += InputBox_KeyDown;
            PasswordBox.KeyDown += InputBox_KeyDown;

            // Add Caps Lock detection
            UserNameBox.GotFocus += CheckCapsLock;
            PasswordBox.GotFocus += CheckCapsLock;
            UserNameBox.KeyDown += CheckCapsLockOnKeyPress;
            PasswordBox.KeyDown += CheckCapsLockOnKeyPress;
            UserNameBox.LostFocus += HideCapsLockWarning;
            PasswordBox.LostFocus += (s, e) => { if (!UserNameBox.IsFocused) HideCapsLockWarning(s, e); };

            using (var db = new AppDbContext())
            {
                db.Database.EnsureCreated();
                db.EnsureAdminExists();
            }
        }

        private void InputBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                SignIn_Click(sender, e);
            }
        }

        private void CheckCapsLock(object sender, RoutedEventArgs e)
        {
            if (Keyboard.IsKeyToggled(Key.CapsLock))
            {
                CapsLockWarning.Visibility = Visibility.Visible;
            }
            else
            {
                CapsLockWarning.Visibility = Visibility.Collapsed;
            }
        }

        private void CheckCapsLockOnKeyPress(object sender, KeyEventArgs e)
        {
            if (Keyboard.IsKeyToggled(Key.CapsLock))
            {
                CapsLockWarning.Visibility = Visibility.Visible;
            }
            else
            {
                CapsLockWarning.Visibility = Visibility.Collapsed;
            }
        }

        private void HideCapsLockWarning(object sender, RoutedEventArgs e)
        {
            CapsLockWarning.Visibility = Visibility.Collapsed;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        // The app has no mail server, so it can't send a reset email.
        // An admin sets a new password from Employee Management instead.
        private void ForgotPassword_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Ask an admin to set a new password for you.\n\n" +
                "For admins: open Employee Management, choose the person, select Edit Employee and type the new password.",
                "Forgot your password?",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }

        private void SignIn_Click(object sender, RoutedEventArgs e)
        {
            string username = UserNameBox.Text.Trim();
            string password = PasswordBox.Password; // not trimmed: passwords are saved exactly as typed

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Please enter both username and password.",
                    "Missing Information",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            if (_throttle.IsLocked(System.DateTime.Now))
            {
                int seconds = (int)System.Math.Ceiling(_throttle.TimeLeft(System.DateTime.Now).TotalSeconds);
                MessageBox.Show(
                    $"Too many wrong attempts. Please wait {seconds} seconds and try again.",
                    "Sign-in Locked",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            using (var db = new AppDbContext())
            {
                // Case-insensitive username comparison
                var user = db.Users
                    .Include(u => u.Employee)
                    .FirstOrDefault(u =>
                        u.Username.ToLower() == username.ToLower() &&
                        u.IsActive == true
                    );

                if (user != null && !PasswordHasher.VerifyPassword(password, user.Password))
                {
                    user = null;
                }

                if (user == null)
                {
                    _throttle.RecordFailure(System.DateTime.Now);
                    MessageBox.Show(
                        "Invalid username or password.",
                        "Login Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                    return;
                }

                // Someone who has left keeps their records but can't sign in.
                // Only say so once the password is right.
                if (user.Employee != null && !user.Employee.IsActive)
                {
                    MessageBox.Show(
                        "This account has been turned off. Please talk to an admin if that's a mistake.",
                        "Account Not Active",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                    return;
                }

                _throttle.RecordSuccess();
                Session.Current = user;
                user.LastLoginDate = System.DateTime.Now;
                db.SaveChanges();

                var dashboard = new DashboardWindow(user);
                dashboard.Show();

                this.Close();
            }
        }
    }
}