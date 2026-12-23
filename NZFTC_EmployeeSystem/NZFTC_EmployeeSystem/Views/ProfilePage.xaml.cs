using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;
using NZFTC_EmployeeSystem.Themes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace NZFTC_EmployeeSystem.Views
{
    public partial class ProfilePage : Page
    {
        private readonly User _currentUser;
        private const long MaxPictureBytes = 10 * 1024 * 1024;

        // Shared, so opening the page again doesn't give more guesses
        private static readonly LoginThrottle PasswordGuesses = new LoginThrottle();

        public ProfilePage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            PasswordRuleText.Text = $"Use at least {PasswordRules.ShortestLength} characters. A few words you'll remember works well.";
            LoadProfile();
        }

        private void LoadProfile()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    // Get employee with department information
                    var employee = db.Employees
                        .Include(e => e.Department)
                        .FirstOrDefault(e => e.Id == _currentUser.EmployeeId);

                    if (employee != null)
                    {
                        // Display employee information
                        FullNameText.Text = employee.FullName;
                        InitialsText.Text = InitialsConverter.From(employee.FullName);
                        JobLineText.Text = string.Join(", ", new[] { employee.JobTitle, employee.Department?.Name }
                            .Where(part => !string.IsNullOrWhiteSpace(part)));
                        EmailText.Text = employee.Email;
                        PhoneText.Text = employee.PhoneNumber;
                        JobTitleText.Text = employee.JobTitle;
                        DepartmentText.Text = employee.Department?.Name ?? string.Empty;
                        HireDateText.Text = employee.HireDate.ToString("d MMMM yyyy");
                        SalaryText.Text = employee.Salary.ToString("C");
                        AnnualLeaveText.Text = employee.AnnualLeaveBalance.ToString();
                        SickLeaveText.Text = employee.SickLeaveBalance.ToString();

                        // Load profile picture
                        LoadProfilePicture(employee.ProfilePicturePath);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error loading profile: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void LoadProfilePicture(string? picturePath)
        {
            if (string.IsNullOrEmpty(picturePath))
            {
                // No picture set, show default avatar
                ProfilePictureImage.Visibility = Visibility.Collapsed;
                DefaultAvatar.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                // Check if it's a preset avatar or custom picture
                if (picturePath.StartsWith("avatar_"))
                {
                    // It's a preset avatar from /Images folder
                    LoadAvatarImage(picturePath);
                }
                else
                {
                    // It's a custom uploaded picture from ProfilePictures folder
                    LoadCustomPicture(picturePath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading picture: {ex.Message}");
                // On any error, show the initials
                ProfilePictureImage.Source = null;
                ProfilePictureImage.Visibility = Visibility.Collapsed;
                DefaultAvatar.Visibility = Visibility.Visible;
            }
        }

        private void LoadAvatarImage(string avatarFileName)
        {
            try
            {
                // Clear previous image source
                ProfilePictureImage.Source = null;

                // Extract actual filename (remove "avatar_" prefix)
                string actualFileName = avatarFileName.Replace("avatar_", "");

                // Build pack URI for embedded resource images
                string packUri = $"pack://application:,,,/Images/{actualFileName}";

                System.Diagnostics.Debug.WriteLine($"Loading avatar: {actualFileName}");
                System.Diagnostics.Debug.WriteLine($"Pack URI: {packUri}");

                // Create and load the bitmap
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(packUri, UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                // REMOVED: bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                bitmap.EndInit();
                bitmap.Freeze(); // Freeze for better performance

                System.Diagnostics.Debug.WriteLine($"Bitmap loaded successfully");

                // Update UI - only after successful load
                ProfilePictureImage.Source = bitmap;
                ProfilePictureImage.Visibility = Visibility.Visible;
                DefaultAvatar.Visibility = Visibility.Collapsed;

                System.Diagnostics.Debug.WriteLine($"Avatar display complete - image should be visible");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR loading avatar: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");

                // Show the initials on error
                ProfilePictureImage.Source = null;
                ProfilePictureImage.Visibility = Visibility.Collapsed;
                DefaultAvatar.Visibility = Visibility.Visible;
            }
        }

        private void LoadCustomPicture(string picturePath)
        {
            string fullPath = GetProfilePicturePath(picturePath);

            System.Diagnostics.Debug.WriteLine($"LoadCustomPicture called");
            System.Diagnostics.Debug.WriteLine($"  Picture path parameter: {picturePath}");
            System.Diagnostics.Debug.WriteLine($"  Full resolved path: {fullPath}");
            System.Diagnostics.Debug.WriteLine($"  File exists: {File.Exists(fullPath)}");

            if (!File.Exists(fullPath))
            {
                System.Diagnostics.Debug.WriteLine($"ERROR: File does not exist at: {fullPath}");
                ProfilePictureImage.Source = null;
                ProfilePictureImage.Visibility = Visibility.Collapsed;
                DefaultAvatar.Visibility = Visibility.Visible;
                return;
            }

            try
            {
                // Clear any previous image to release file locks
                ProfilePictureImage.Source = null;

                // Force UI update
                ProfilePictureImage.UpdateLayout();

                System.Diagnostics.Debug.WriteLine($"  Opening file stream...");

                // Load image from file stream - FIXED: Removed CreateOptions that was causing the error
                using (var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    System.Diagnostics.Debug.WriteLine($"  File stream opened, length: {stream.Length} bytes");

                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    // REMOVED: bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bitmap.StreamSource = stream;
                    bitmap.EndInit();
                    bitmap.Freeze(); // Freeze for better performance and to release the stream

                    System.Diagnostics.Debug.WriteLine($"  Bitmap created, size: {bitmap.PixelWidth}x{bitmap.PixelHeight}");

                    ProfilePictureImage.Source = bitmap;
                }

                System.Diagnostics.Debug.WriteLine($"Custom picture loaded successfully");

                // Update visibility after successful load
                ProfilePictureImage.Visibility = Visibility.Visible;
                DefaultAvatar.Visibility = Visibility.Collapsed;

                System.Diagnostics.Debug.WriteLine($"Visibility updated: ProfilePictureImage=Visible, DefaultAvatar=Collapsed");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR loading custom picture: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Exception type: {ex.GetType().Name}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                ProfilePictureImage.Source = null;
                ProfilePictureImage.Visibility = Visibility.Collapsed;
                DefaultAvatar.Visibility = Visibility.Visible;
            }
        }

        private string GetProfilePicturePath(string fileName)
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var projectRoot = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.FullName ?? baseDir;
            var picturesFolder = Path.Combine(projectRoot, "ProfilePictures");
            return Path.Combine(picturesFolder, fileName);
        }

        private string EnsureProfilePicturesFolder()
        {
            var baseDir = AppDomain.CurrentDomain.BaseDirectory;
            var projectRoot = Directory.GetParent(baseDir)?.Parent?.Parent?.Parent?.FullName ?? baseDir;
            var picturesFolder = Path.Combine(projectRoot, "ProfilePictures");

            if (!Directory.Exists(picturesFolder))
            {
                Directory.CreateDirectory(picturesFolder);
            }

            return picturesFolder;
        }

        // Clears out this employee's earlier uploads. Runs last, once the new picture
        // is saved, so a failed upload never costs someone the picture they had.
        private void DeleteOldPictures(string? keepFileName)
        {
            try
            {
                string picturesFolder = EnsureProfilePicturesFolder();
                foreach (string oldFile in Directory.GetFiles(picturesFolder, $"employee_{_currentUser.EmployeeId}_*"))
                {
                    if (Path.GetFileName(oldFile) == keepFileName) continue;

                    try
                    {
                        File.Delete(oldFile);
                        System.Diagnostics.Debug.WriteLine($"Deleted old custom picture: {oldFile}");
                    }
                    catch (Exception deleteEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"Could not delete old picture: {deleteEx.Message}");
                    }
                }
            }
            catch (Exception cleanupEx)
            {
                System.Diagnostics.Debug.WriteLine($"Cleanup error: {cleanupEx.Message}");
                // Continue even if cleanup fails
            }
        }

        // The file name can say .png and still be anything, so try to open it as a picture
        private static bool IsPicture(string filePath)
        {
            try
            {
                using (var stream = File.OpenRead(filePath))
                {
                    var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    return decoder.Frames.Count > 0 && decoder.Frames[0].PixelWidth > 0;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Not a picture: {ex.Message}");
                return false;
            }
        }

        private void SelectAvatar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is string avatarFileName)
                {
                    System.Diagnostics.Debug.WriteLine($"Avatar clicked: {avatarFileName}");

                    using (var db = new AppDbContext())
                    {
                        // Find employee and update their avatar
                        var employee = db.Employees.Find(_currentUser.EmployeeId);
                        if (employee != null)
                        {
                            string newPath = $"avatar_{avatarFileName}";
                            System.Diagnostics.Debug.WriteLine($"Saving to database: {newPath}");

                            employee.ProfilePicturePath = newPath;
                            db.SaveChanges();

                            System.Diagnostics.Debug.WriteLine($"Database saved, now loading picture");

                            // Delete any old custom pictures for this employee when switching to avatar
                            DeleteOldPictures(null);

                            // Reload the profile picture BEFORE showing message
                            LoadProfilePicture(newPath);

                            // Update the dashboard avatar too
                            var dashboardWindow = Window.GetWindow(this) as DashboardWindow;
                            if (dashboardWindow != null)
                            {
                                dashboardWindow.RefreshUserAvatar();
                            }

                            MessageBox.Show(
                                "Avatar selected successfully!",
                                "Success",
                                MessageBoxButton.OK,
                                MessageBoxImage.Information);

                            // Force refresh after message box (in case focus changed things)
                            LoadProfilePicture(newPath);
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"ERROR: Employee not found with ID: {_currentUser.EmployeeId}");
                        }
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"ERROR: Button or Tag is null");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in SelectAvatar_Click: {ex.Message}");
                MessageBox.Show(
                    $"Error selecting avatar: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void UploadPicture_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new OpenFileDialog
                {
                    Title = "Select Profile Picture",
                    Filter = "Image Files (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    string selectedFile = openFileDialog.FileName;

                    if (!File.Exists(selectedFile))
                    {
                        MessageBox.Show(
                            "File not found.",
                            "Error",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    if (new FileInfo(selectedFile).Length > MaxPictureBytes)
                    {
                        MessageBox.Show(
                            "That picture is too big. Please choose one under 10 MB.",
                            "Picture Too Big",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    if (!IsPicture(selectedFile))
                    {
                        MessageBox.Show(
                            "That file isn't a picture we can open. Please choose a JPG, PNG or BMP.",
                            "Not a Picture",
                            MessageBoxButton.OK,
                            MessageBoxImage.Warning);
                        return;
                    }

                    // Create unique filename with timestamp - this forces a NEW file each time
                    string picturesFolder = EnsureProfilePicturesFolder();
                    string extension = Path.GetExtension(selectedFile);
                    long timestamp = DateTime.Now.Ticks;
                    string newFileName = $"employee_{_currentUser.EmployeeId}_{timestamp}{extension}";
                    string destinationPath = Path.Combine(picturesFolder, newFileName);

                    // Copy new picture
                    System.Diagnostics.Debug.WriteLine($"Copying file from: {selectedFile}");
                    System.Diagnostics.Debug.WriteLine($"Copying file to: {destinationPath}");
                    File.Copy(selectedFile, destinationPath, true); // Overwrite if exists

                    // Verify file was copied
                    if (!File.Exists(destinationPath))
                    {
                        throw new Exception($"File was not copied successfully to {destinationPath}");
                    }
                    System.Diagnostics.Debug.WriteLine($"File copied successfully, size: {new FileInfo(destinationPath).Length} bytes");

                    // Update database with new filename
                    using (var db = new AppDbContext())
                    {
                        var employee = db.Employees.Find(_currentUser.EmployeeId);
                        if (employee != null)
                        {
                            employee.ProfilePicturePath = newFileName;
                            db.SaveChanges();
                            System.Diagnostics.Debug.WriteLine($"Database updated with filename: {newFileName}");
                        }
                        else
                        {
                            throw new Exception($"Employee not found with ID: {_currentUser.EmployeeId}");
                        }
                    }

                    // Delete ALL old pictures for this employee (all extensions)
                    DeleteOldPictures(newFileName);

                    // Load the new profile picture
                    System.Diagnostics.Debug.WriteLine($"About to load profile picture: {newFileName}");
                    LoadProfilePicture(newFileName);
                    System.Diagnostics.Debug.WriteLine($"Profile picture loaded");

                    // Update the dashboard avatar too
                    var dashboardWindow = Window.GetWindow(this) as DashboardWindow;
                    if (dashboardWindow != null)
                    {
                        dashboardWindow.RefreshUserAvatar();
                    }

                    MessageBox.Show(
                        "Picture uploaded successfully!",
                        "Success",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);

                    // Force refresh after message box
                    LoadProfilePicture(newFileName);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR in UploadPicture_Click: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                MessageBox.Show(
                    $"Error uploading picture: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ChangePassword_Click(object sender, RoutedEventArgs e)
        {
            string chosen = NewPasswordBox.Password;
            if (PasswordRules.Problem(CurrentPasswordBox.Password, chosen, RepeatPasswordBox.Password, _currentUser.Username) is string problem)
            {
                ShowPasswordProblem(problem);
                return;
            }

            if (PasswordGuesses.IsLocked(DateTime.Now))
            {
                ShowPasswordProblem($"Too many wrong attempts. Please wait {Math.Ceiling(PasswordGuesses.TimeLeft(DateTime.Now).TotalSeconds)} seconds and try again.");
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                {
                    var user = db.Users.Find(_currentUser.Id);
                    if (user == null || !PasswordHasher.VerifyPassword(CurrentPasswordBox.Password, user.Password))
                    {
                        PasswordGuesses.RecordFailure(DateTime.Now);
                        ShowPasswordProblem("That isn't the password you use now.");
                        return;
                    }

                    user.Password = PasswordHasher.HashPassword(chosen);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error changing your password: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            PasswordGuesses.RecordSuccess();
            CurrentPasswordBox.Clear();
            NewPasswordBox.Clear();
            RepeatPasswordBox.Clear();
            MessageBox.Show(
                "Your password has been changed. Use the new one next time you sign in.",
                "Password Changed",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private static void ShowPasswordProblem(string problem) =>
            MessageBox.Show(problem, "Password Not Changed", MessageBoxButton.OK, MessageBoxImage.Warning);

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            string helpMessage = "View Your Information:\n" +
                "• Personal details including contact info and job title\n" +
                "• Department and hire date information\n" +
                "• Current salary and leave balances\n\n" +
                "Profile Picture:\n" +
                "• Choose from 4 preset avatars (hamster, panda, bee, frog)\n" +
                "• Or upload your own photo using 'Upload Custom'\n" +
                "• Accepted formats: JPG, PNG, BMP\n" +
                "• Your picture appears throughout the system\n\n" +
                "Leave Balances:\n" +
                "• Annual Leave: Vacation days remaining\n" +
                "• Sick Leave: Days available for illness\n" +
                "• Balances automatically update when leave is approved\n\n" +
                "Password:\n" +
                "• Type the one you use now, then the new one twice\n" +
                "• If you've forgotten it, an admin can set a new one for you\n\n";

            if (_currentUser.Role == "Admin")
            {
                helpMessage += "Admin Note:\n" +
                    "To edit employee details, use the Employee Management page.";
            }

            MessageBox.Show(
                helpMessage,
                "Profile Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }
    }
}
