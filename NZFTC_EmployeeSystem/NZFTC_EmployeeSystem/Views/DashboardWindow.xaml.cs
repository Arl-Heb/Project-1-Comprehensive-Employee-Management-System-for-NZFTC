using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;
using NZFTC_EmployeeSystem.Views;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using NZFTC_EmployeeSystem.Themes;

namespace NZFTC_EmployeeSystem.Views
{

    public partial class DashboardWindow : Window
    {
        // The currently logged-in user
        private readonly User _currentUser;

        // Tracks whether the sidebar menu is collapsed (true) or expanded (false)
        private bool _isMenuCollapsed = false;


        /// Constructor - initializes the dashboard with user-specific navigation

        /// <param name="currentUser">The logged-in user</param>
        public DashboardWindow(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;

            // Set welcome message with user's full name or username so like welcome 'James Smith'
            WelcomeText.Text = $"Welcome, {_currentUser.Employee?.FullName ?? _currentUser.Username}";
            RoleText.Text = _currentUser.Role;
            UserInitials.Text = InitialsConverter.From(_currentUser.Employee?.FullName ?? _currentUser.Username);

            // Load user's profile picture if available
            LoadUserProfilePicture();

            // Customize menu based on user role
            CustomizeMenuForRole();

            // Keep the bell up to date
            StartBell();

            // Automatically load Dashboard page on startup
            ContentFrame.Navigate(new DashboardHomePage(_currentUser));
            SetActiveButton("Dashboard");
        }

        // Forget the page we came from. The mouse back button would otherwise bring
        // it back with its database closed and the wrong title above it.
        private void ContentFrame_Navigated(object sender, NavigationEventArgs e)
        {
            while (ContentFrame.CanGoBack)
                ContentFrame.RemoveBackEntry();

            CountUnreadNotices();
        }


        private void CustomizeMenuForRole()
        {
            // ADMIN - Full access to all features
            if (_currentUser.Role == "Admin")
            {
                // Show admin and trainer menu items
                AdminTrainerMenuPanel.Visibility = Visibility.Visible;

                // Show admin-only items
                AdminOnlyMenuPanel.Visibility = Visibility.Visible;

                // Show holidays for admin (they can see company holidays)
                HolidaysButtonGrid.Visibility = Visibility.Visible;

                // Hide employee-specific buttons (My Training, My Pay, Leave, Grievance)
                MyTrainingButtonGrid.Visibility = Visibility.Collapsed;
                MyPayButtonGrid.Visibility = Visibility.Collapsed;
                LeaveButtonGrid.Visibility = Visibility.Collapsed;
                GrievanceButtonGrid.Visibility = Visibility.Collapsed;
            }
            // WORKPLACE TRAINER - Training and department management access
            else if (_currentUser.Role == "Workplace Trainer")
            {
                // Show: Dashboard, Account, Employee Management, Departments, Holidays, About
                // Hide: Leave Management, Payroll, Grievances, My Training, My Pay, Leave, Grievance

                // Show admin and trainer menu items (Employee Management, Departments)
                AdminTrainerMenuPanel.Visibility = Visibility.Visible;

                // Hide admin-only items (Payroll, Leave Management, Grievances)
                AdminOnlyMenuPanel.Visibility = Visibility.Collapsed;

                // Show holidays for trainers
                HolidaysButtonGrid.Visibility = Visibility.Visible;

                // Hide employee-specific buttons (My Training, My Pay, Leave, Grievance)
                MyTrainingButtonGrid.Visibility = Visibility.Collapsed;
                MyPayButtonGrid.Visibility = Visibility.Collapsed;
                LeaveButtonGrid.Visibility = Visibility.Collapsed;
                GrievanceButtonGrid.Visibility = Visibility.Collapsed;
            }
            // EMPLOYEE - Basic access
            else // Default to Employee role
            {
                // Show: Dashboard, Account, My Training, My Pay, Holidays, Leave, Grievance, About
                // Hide: Employee Management, Departments, Payroll, Leave Management, Grievances

                // Hide admin and trainer sections
                AdminTrainerMenuPanel.Visibility = Visibility.Collapsed;
                AdminOnlyMenuPanel.Visibility = Visibility.Collapsed;

                // Show employee-specific buttons
                MyTrainingButtonGrid.Visibility = Visibility.Visible;
                MyPayButtonGrid.Visibility = Visibility.Visible;
                HolidaysButtonGrid.Visibility = Visibility.Visible;
                LeaveButtonGrid.Visibility = Visibility.Visible;
                GrievanceButtonGrid.Visibility = Visibility.Visible;
            }
        }


        private void LoadUserProfilePicture()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    // Get employee record for current user
                    var employee = db.Employees.FirstOrDefault(e => e.Id == _currentUser.EmployeeId);

                    // Check if employee has a profile picture path set
                    if (employee != null && !string.IsNullOrEmpty(employee.ProfilePicturePath))
                    {
                        // Check if it's a preset avatar or custom picture
                        if (employee.ProfilePicturePath.StartsWith("avatar_"))
                        {
                            // Load preset avatar from resources
                            LoadDashboardAvatarImage(employee.ProfilePicturePath);
                        }
                        else
                        {
                            // Load custom uploaded picture
                            string fullPath = GetProfilePicturePath(employee.ProfilePicturePath);

                            // Verify file exists before trying to load it
                            if (File.Exists(fullPath))
                            {
                                try
                                {
                                    // Load image file into bitmap
                                    using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                                    {
                                        var bitmap = new BitmapImage();
                                        bitmap.BeginInit();
                                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                                        // REMOVED: bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                                        bitmap.StreamSource = stream;
                                        bitmap.EndInit();
                                        bitmap.Freeze();

                                        // Display profile picture and hide default avatar
                                        UserProfilePicture.Source = bitmap;
                                        UserProfilePicture.Visibility = Visibility.Visible;
                                        DefaultUserAvatar.Visibility = Visibility.Collapsed;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    System.Diagnostics.Debug.WriteLine($"Error loading dashboard custom picture: {ex.Message}");
                                    // If image fails to load, show default avatar
                                    UserProfilePicture.Source = null;
                                    UserProfilePicture.Visibility = Visibility.Collapsed;
                                    DefaultUserAvatar.Visibility = Visibility.Visible;
                                }
                            }
                            else
                            {
                                // File doesn't exist, show default
                                UserProfilePicture.Source = null;
                                UserProfilePicture.Visibility = Visibility.Collapsed;
                                DefaultUserAvatar.Visibility = Visibility.Visible;
                            }
                        }
                    }
                    else
                    {
                        // No picture set, show default
                        UserProfilePicture.Source = null;
                        UserProfilePicture.Visibility = Visibility.Collapsed;
                        DefaultUserAvatar.Visibility = Visibility.Visible;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in LoadUserProfilePicture: {ex.Message}");
                // If any error occurs, show default avatar
                UserProfilePicture.Source = null;
                UserProfilePicture.Visibility = Visibility.Collapsed;
                DefaultUserAvatar.Visibility = Visibility.Visible;
            }
        }

        /// <summary>
        /// Loads a preset avatar image from resources
        /// </summary>
        private void LoadDashboardAvatarImage(string avatarFileName)
        {
            try
            {
                // Clear previous image
                UserProfilePicture.Source = null;

                string actualFileName = avatarFileName.Replace("avatar_", "");
                string packUri = $"pack://application:,,,/Images/{actualFileName}";

                System.Diagnostics.Debug.WriteLine($"Loading dashboard avatar: {actualFileName}");

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(packUri, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                // REMOVED: bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.EndInit();
                bitmap.Freeze();

                UserProfilePicture.Source = bitmap;
                UserProfilePicture.Visibility = Visibility.Visible;
                DefaultUserAvatar.Visibility = Visibility.Collapsed;

                System.Diagnostics.Debug.WriteLine($"Dashboard avatar loaded successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading dashboard avatar: {ex.Message}");
                UserProfilePicture.Source = null;
                UserProfilePicture.Visibility = Visibility.Collapsed;
                DefaultUserAvatar.Visibility = Visibility.Visible;
            }
        }


        public void RefreshUserAvatar()
        {
            LoadUserProfilePicture();
        }


        /// Constructs the full file path to the profile picture
        /// Looks in the ProfilePictures folder in the project root

        private string GetProfilePicturePath(string fileName)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var projectRoot = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.FullName ?? baseDir;
            var picturesFolder = Path.Combine(projectRoot, "ProfilePictures");
            return Path.Combine(picturesFolder, fileName);
        }

        // Menu buttons for the pages added after the first version. They all behave the same,
        // so the methods below can loop over them. The hidden ones are inside hidden panels
        private (string Name, Button Expanded, Button Collapsed)[] LaterPages => new[]
        {
            ("Calendar", CalendarButtonExpanded, CalendarButtonCollapsed),
            ("Expenses", ExpensesButtonExpanded, ExpensesButtonCollapsed),
            ("People", PeopleButtonExpanded, PeopleButtonCollapsed),
            ("News", NewsButtonExpanded, NewsButtonCollapsed),
            ("Reports", ReportsButtonExpanded, ReportsButtonCollapsed),
            ("ActivityLog", ActivityLogButtonExpanded, ActivityLogButtonCollapsed),
            ("Backups", BackupsButtonExpanded, BackupsButtonCollapsed)
        };

        /// Updates all menu buttons to show which page is currently active
        /// Sets Tag="Active" on the current page button to light the button up

        private void SetActiveButton(string buttonName)
        {
            foreach (var page in LaterPages)
                page.Expanded.Tag = page.Collapsed.Tag = page.Name == buttonName ? "Active" : null;

            // Clear all button active states first
            DashboardButtonExpanded.Tag = null;
            DashboardButtonCollapsed.Tag = null;
            AccountButtonExpanded.Tag = null;
            AccountButtonCollapsed.Tag = null;
            AboutContactButtonExpanded.Tag = null;
            AboutContactButtonCollapsed.Tag = null;

            // Clear employee-specific buttons if visible
            if (MyTrainingButtonGrid.Visibility == Visibility.Visible)
            {
                MyTrainingButtonExpanded.Tag = null;
                MyTrainingButtonCollapsed.Tag = null;
            }
            if (MyPayButtonGrid.Visibility == Visibility.Visible)
            {
                MyPayButtonExpanded.Tag = null;
                MyPayButtonCollapsed.Tag = null;
            }
            if (HolidaysButtonGrid.Visibility == Visibility.Visible)
            {
                HolidaysButtonExpanded.Tag = null;
                HolidaysButtonCollapsed.Tag = null;
            }
            if (LeaveButtonGrid.Visibility == Visibility.Visible)
            {
                LeaveButtonExpanded.Tag = null;
                LeaveButtonCollapsed.Tag = null;
            }
            if (GrievanceButtonGrid.Visibility == Visibility.Visible)
            {
                GrievanceButtonExpanded.Tag = null;
                GrievanceButtonCollapsed.Tag = null;
            }

            // Clear admin/trainer buttons if visible
            if (AdminTrainerMenuPanel.Visibility == Visibility.Visible)
            {
                EmployeeManagementButtonExpanded.Tag = null;
                EmployeeManagementButtonCollapsed.Tag = null;
                DepartmentsButtonExpanded.Tag = null;
                DepartmentsButtonCollapsed.Tag = null;
            }

            // Clear admin-only buttons if visible
            if (AdminOnlyMenuPanel.Visibility == Visibility.Visible)
            {
                PayrollButtonExpanded.Tag = null;
                PayrollButtonCollapsed.Tag = null;
                LeaveManagementButtonExpanded.Tag = null;
                LeaveManagementButtonCollapsed.Tag = null;
                GrievancesButtonExpanded.Tag = null;
                GrievancesButtonCollapsed.Tag = null;
            }

            // Set the active button based on the current page
            switch (buttonName)
            {
                case "Dashboard":
                    DashboardButtonExpanded.Tag = "Active";
                    DashboardButtonCollapsed.Tag = "Active";
                    break;
                case "Account":
                    AccountButtonExpanded.Tag = "Active";
                    AccountButtonCollapsed.Tag = "Active";
                    break;
                case "AboutContact":
                    AboutContactButtonExpanded.Tag = "Active";
                    AboutContactButtonCollapsed.Tag = "Active";
                    break;
                case "MyTraining":
                    MyTrainingButtonExpanded.Tag = "Active";
                    MyTrainingButtonCollapsed.Tag = "Active";
                    break;
                case "MyPay":
                    MyPayButtonExpanded.Tag = "Active";
                    MyPayButtonCollapsed.Tag = "Active";
                    break;
                case "Holidays":
                    HolidaysButtonExpanded.Tag = "Active";
                    HolidaysButtonCollapsed.Tag = "Active";
                    break;
                case "Leave":
                    LeaveButtonExpanded.Tag = "Active";
                    LeaveButtonCollapsed.Tag = "Active";
                    break;
                case "Grievance":
                    GrievanceButtonExpanded.Tag = "Active";
                    GrievanceButtonCollapsed.Tag = "Active";
                    break;
                case "EmployeeManagement":
                    EmployeeManagementButtonExpanded.Tag = "Active";
                    EmployeeManagementButtonCollapsed.Tag = "Active";
                    break;
                case "Departments":
                    DepartmentsButtonExpanded.Tag = "Active";
                    DepartmentsButtonCollapsed.Tag = "Active";
                    break;
                case "Payroll":
                    PayrollButtonExpanded.Tag = "Active";
                    PayrollButtonCollapsed.Tag = "Active";
                    break;
                case "LeaveManagement":
                    LeaveManagementButtonExpanded.Tag = "Active";
                    LeaveManagementButtonCollapsed.Tag = "Active";
                    break;
                case "Grievances":
                    GrievancesButtonExpanded.Tag = "Active";
                    GrievancesButtonCollapsed.Tag = "Active";
                    break;
            }
        }

        #region Hamburger Menu

        // Below this width the pages need the room more than the menu does
        private const double NarrowWidth = 1250;

        // Below this one the search box in the header turns into an icon
        private const double SearchBoxWidth = 1400;

        /// <summary>
        /// Tucks the menu away when the window gets narrow, and brings it back when there is room again
        /// </summary>
        private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            bool isNarrow = e.NewSize.Width < NarrowWidth;
            bool wasNarrow = e.PreviousSize.Width > 0 && e.PreviousSize.Width < NarrowWidth;

            if (isNarrow != wasNarrow && isNarrow != _isMenuCollapsed)
                HamburgerButton_Click(this, new RoutedEventArgs());

            bool hasRoom = e.NewSize.Width >= SearchBoxWidth;
            SearchWideButton.Visibility = hasRoom ? Visibility.Visible : Visibility.Collapsed;
            SearchIconButton.Visibility = hasRoom ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Handles the hamburger button click to toggle menu collapse/expand
        /// </summary>
        private void HamburgerButton_Click(object sender, RoutedEventArgs e)
        {
            // Get the storyboard resources for animation
            var collapseStoryboard = (Storyboard)this.Resources["CollapseMenu"];
            var expandStoryboard = (Storyboard)this.Resources["ExpandMenu"];

            // Toggle the collapse state
            if (_isMenuCollapsed)
            {
                // Expand the menu
                expandStoryboard.Begin();

                // Show expanded buttons, hide collapsed buttons
                ShowExpandedButtons();

                // Update state
                _isMenuCollapsed = false;
            }
            else
            {
                // Collapse the menu
                collapseStoryboard.Begin();

                // Show collapsed buttons, hide expanded buttons
                ShowCollapsedButtons();

                // Update state
                _isMenuCollapsed = true;
            }
        }

        /// <summary>
        /// Shows expanded menu buttons and hides collapsed versions
        /// </summary>
        private void ShowExpandedButtons()
        {
            BrandText.Visibility = Visibility.Visible;

            foreach (var page in LaterPages)
            {
                page.Expanded.Visibility = Visibility.Visible;
                page.Collapsed.Visibility = Visibility.Collapsed;
            }

            // Dashboard button
            DashboardButtonExpanded.Visibility = Visibility.Visible;
            DashboardButtonCollapsed.Visibility = Visibility.Collapsed;

            // Account button
            AccountButtonExpanded.Visibility = Visibility.Visible;
            AccountButtonCollapsed.Visibility = Visibility.Collapsed;

            // About/Contact button
            AboutContactButtonExpanded.Visibility = Visibility.Visible;
            AboutContactButtonCollapsed.Visibility = Visibility.Collapsed;

            // Employee-specific buttons
            if (MyTrainingButtonGrid.Visibility == Visibility.Visible)
            {
                MyTrainingButtonExpanded.Visibility = Visibility.Visible;
                MyTrainingButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            if (MyPayButtonGrid.Visibility == Visibility.Visible)
            {
                MyPayButtonExpanded.Visibility = Visibility.Visible;
                MyPayButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            if (HolidaysButtonGrid.Visibility == Visibility.Visible)
            {
                HolidaysButtonExpanded.Visibility = Visibility.Visible;
                HolidaysButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            if (LeaveButtonGrid.Visibility == Visibility.Visible)
            {
                LeaveButtonExpanded.Visibility = Visibility.Visible;
                LeaveButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            if (GrievanceButtonGrid.Visibility == Visibility.Visible)
            {
                GrievanceButtonExpanded.Visibility = Visibility.Visible;
                GrievanceButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            // Admin/Trainer buttons
            if (AdminTrainerMenuPanel.Visibility == Visibility.Visible)
            {
                EmployeeManagementButtonExpanded.Visibility = Visibility.Visible;
                EmployeeManagementButtonCollapsed.Visibility = Visibility.Collapsed;

                DepartmentsButtonExpanded.Visibility = Visibility.Visible;
                DepartmentsButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            // Admin-only buttons
            if (AdminOnlyMenuPanel.Visibility == Visibility.Visible)
            {
                PayrollButtonExpanded.Visibility = Visibility.Visible;
                PayrollButtonCollapsed.Visibility = Visibility.Collapsed;

                LeaveManagementButtonExpanded.Visibility = Visibility.Visible;
                LeaveManagementButtonCollapsed.Visibility = Visibility.Collapsed;

                GrievancesButtonExpanded.Visibility = Visibility.Visible;
                GrievancesButtonCollapsed.Visibility = Visibility.Collapsed;
            }

            // Show logo when menu is expanded
            LogoPanel.Visibility = Visibility.Visible;
        }

        /// <summary>
        /// Shows collapsed menu buttons and hides expanded versions
        /// </summary>
        private void ShowCollapsedButtons()
        {
            BrandText.Visibility = Visibility.Collapsed;

            foreach (var page in LaterPages)
            {
                page.Expanded.Visibility = Visibility.Collapsed;
                page.Collapsed.Visibility = Visibility.Visible;
            }

            // Dashboard button
            DashboardButtonExpanded.Visibility = Visibility.Collapsed;
            DashboardButtonCollapsed.Visibility = Visibility.Visible;

            // Account button
            AccountButtonExpanded.Visibility = Visibility.Collapsed;
            AccountButtonCollapsed.Visibility = Visibility.Visible;

            // About/Contact button
            AboutContactButtonExpanded.Visibility = Visibility.Collapsed;
            AboutContactButtonCollapsed.Visibility = Visibility.Visible;

            // Employee-specific buttons
            if (MyTrainingButtonGrid.Visibility == Visibility.Visible)
            {
                MyTrainingButtonExpanded.Visibility = Visibility.Collapsed;
                MyTrainingButtonCollapsed.Visibility = Visibility.Visible;
            }

            if (MyPayButtonGrid.Visibility == Visibility.Visible)
            {
                MyPayButtonExpanded.Visibility = Visibility.Collapsed;
                MyPayButtonCollapsed.Visibility = Visibility.Visible;
            }

            if (HolidaysButtonGrid.Visibility == Visibility.Visible)
            {
                HolidaysButtonExpanded.Visibility = Visibility.Collapsed;
                HolidaysButtonCollapsed.Visibility = Visibility.Visible;
            }

            if (LeaveButtonGrid.Visibility == Visibility.Visible)
            {
                LeaveButtonExpanded.Visibility = Visibility.Collapsed;
                LeaveButtonCollapsed.Visibility = Visibility.Visible;
            }

            if (GrievanceButtonGrid.Visibility == Visibility.Visible)
            {
                GrievanceButtonExpanded.Visibility = Visibility.Collapsed;
                GrievanceButtonCollapsed.Visibility = Visibility.Visible;
            }

            // Admin/Trainer buttons
            if (AdminTrainerMenuPanel.Visibility == Visibility.Visible)
            {
                EmployeeManagementButtonExpanded.Visibility = Visibility.Collapsed;
                EmployeeManagementButtonCollapsed.Visibility = Visibility.Visible;

                DepartmentsButtonExpanded.Visibility = Visibility.Collapsed;
                DepartmentsButtonCollapsed.Visibility = Visibility.Visible;
            }

            // Admin-only buttons
            if (AdminOnlyMenuPanel.Visibility == Visibility.Visible)
            {
                PayrollButtonExpanded.Visibility = Visibility.Collapsed;
                PayrollButtonCollapsed.Visibility = Visibility.Visible;

                LeaveManagementButtonExpanded.Visibility = Visibility.Collapsed;
                LeaveManagementButtonCollapsed.Visibility = Visibility.Visible;

                GrievancesButtonExpanded.Visibility = Visibility.Collapsed;
                GrievancesButtonCollapsed.Visibility = Visibility.Visible;
            }

            // Hide logo when menu is collapsed
            LogoPanel.Visibility = Visibility.Collapsed;
        }

        #endregion

        #region Navigation Methods

        /// <summary>
        /// Navigates to Dashboard home page
        /// </summary>
        private void Dashboard_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new DashboardHomePage(_currentUser));
                PageTitleText.Text = "Dashboard";
                SetActiveButton("Dashboard");
            }
            catch
            {
                MessageBox.Show("Error loading Dashboard page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Profile/Account page
        /// </summary>
        private void Account_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new ProfilePage(_currentUser));
                PageTitleText.Text = "My Account";
                SetActiveButton("Account");
            }
            catch
            {
                MessageBox.Show("Error loading Profile page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// NEW: Navigates to My Training page
        /// Shows ONLY the logged-in user's training records
        /// Available to Employees only
        /// </summary>
        private void MyTraining_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Navigate to the new MyTrainingPage that shows only current user's training
                ContentFrame.Navigate(new MyTrainingPage(_currentUser));
                PageTitleText.Text = "My Training";
                SetActiveButton("MyTraining");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading My Training page: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        /// <summary>
        /// NEW: Navigates to My Pay page (employee-only)
        /// Shows ONLY the logged-in employee's payslips
        /// </summary>
        private void MyPay_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Navigate to payroll page (it will show only this employee's payslips)
                ContentFrame.Navigate(new PayrollPage(_currentUser));
                PageTitleText.Text = "My Pay";
                SetActiveButton("MyPay");
            }
            catch
            {
                MessageBox.Show("Error loading My Pay page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Holidays page
        /// Shows company holidays and countdown
        /// Available to all roles
        /// </summary>
        private void Holidays_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new HolidaysPage(_currentUser));
                PageTitleText.Text = "Holidays";
                SetActiveButton("Holidays");
            }
            catch
            {
                MessageBox.Show("Error loading Holidays page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Leave page (employee-only)
        /// Shows employee's leave requests and allows submitting new requests
        /// </summary>
        private void Leave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new LeavePage(_currentUser));
                PageTitleText.Text = "Leave";
                SetActiveButton("Leave");
            }
            catch
            {
                MessageBox.Show("Error loading Leave page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Grievance page (employee-only)
        /// Shows employee's grievances and allows submitting new grievances
        /// </summary>
        private void Grievance_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new GrievancesPage(_currentUser));
                PageTitleText.Text = "Grievance";
                SetActiveButton("Grievance");
            }
            catch
            {
                MessageBox.Show("Error loading Grievance page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Shows About/Contact information popup
        /// Available to all users
        /// </summary>
        private void AboutContact_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new Contact_AboutUsPage(_currentUser));
                PageTitleText.Text = "About/Contact";
                SetActiveButton("AboutContact");
            }
            catch
            {
                MessageBox.Show(
                    "Awaiting creation",
                    "About/Contact",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        
        private void ManageEmployees_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new EmployeeManagementPage(_currentUser));
                PageTitleText.Text = "Employee Management";
                SetActiveButton("EmployeeManagement");
            }
            catch
            {
                MessageBox.Show("Error loading Employee Management page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }


        private void Departments_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new DepartmentsPage(_currentUser));
                PageTitleText.Text = "Departments";
                SetActiveButton("Departments");
            }
            catch
            {
                MessageBox.Show("Error loading Departments page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

   
        private void Payroll_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new PayrollPage(_currentUser));
                PageTitleText.Text = "Payroll";
                SetActiveButton("Payroll");
            }
            catch
            {
                MessageBox.Show("Error loading Payroll page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LeaveManagement_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new LeavePage(_currentUser));
                PageTitleText.Text = "Leave Management";
                SetActiveButton("LeaveManagement");
            }
            catch
            {
                MessageBox.Show("Error loading Leave Management page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Grievances_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new GrievancesPage(_currentUser));
                PageTitleText.Text = "Grievances";
                SetActiveButton("Grievances");
            }
            catch
            {
                MessageBox.Show("Error loading Grievances page", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to the Calendar, available to all roles
        /// </summary>
        private void Calendar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new CalendarPage(_currentUser));
                PageTitleText.Text = "Calendar";
                SetActiveButton("Calendar");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Calendar page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to the staff directory, available to all roles
        /// </summary>
        private void People_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new PeoplePage());
                PageTitleText.Text = "People";
                SetActiveButton("People");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading People page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to company news, available to all roles
        /// </summary>
        private void News_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new NewsPage(_currentUser));
                PageTitleText.Text = "News";
                SetActiveButton("News");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading News page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Expenses. Everyone can claim, admins also approve
        /// </summary>
        private void Expenses_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new ExpensesPage(_currentUser));
                PageTitleText.Text = "Expenses";
                SetActiveButton("Expenses");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Expenses page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Reports (admin-only)
        /// </summary>
        private void Reports_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new ReportsPage(_currentUser));
                PageTitleText.Text = "Reports";
                SetActiveButton("Reports");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Reports page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to the Activity Log (admin-only)
        /// </summary>
        private void ActivityLog_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new ActivityLogPage(_currentUser));
                PageTitleText.Text = "Activity Log";
                SetActiveButton("ActivityLog");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Activity Log page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// Navigates to Backups (admin-only)
        /// </summary>
        private void Backups_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ContentFrame.Navigate(new BackupsPage(_currentUser));
                PageTitleText.Text = "Backups";
                SetActiveButton("Backups");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading Backups page: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region Public Navigation Methods for Quick Links

        
        public void NavigateToLeaveManagement()
        {
            LeaveManagement_Click(this, new RoutedEventArgs());
        }

       
        public void NavigateToLeave()
        {
            Leave_Click(this, new RoutedEventArgs());
        }

        
        public void NavigateToGrievance()
        {
            Grievance_Click(this, new RoutedEventArgs());
        }

      
        public void NavigateToPayroll()
        {
            Payroll_Click(this, new RoutedEventArgs());
        }

       
        public void NavigateToDepartments()
        {
            Departments_Click(this, new RoutedEventArgs());
        }

       
        public void NavigateToMyPay()
        {
            MyPay_Click(this, new RoutedEventArgs());
        }

        
        public void NavigateToMyTraining()
        {
            MyTraining_Click(this, new RoutedEventArgs());
        }

       
        public void NavigateToEmployeeManagement()
        {
            ManageEmployees_Click(this, new RoutedEventArgs());
        }


        public void NavigateToNews()
        {
            News_Click(this, new RoutedEventArgs());
        }

        #endregion


        /// Logs out the current user and returns to login screen

        private void Logout_Click(object sender, RoutedEventArgs e) => SignOut();

        public void SignOut()
        {
            Session.Current = null;

            var loginWindow = new LoginWindow();
            loginWindow.Show();
            this.Close();
        }
    }
}