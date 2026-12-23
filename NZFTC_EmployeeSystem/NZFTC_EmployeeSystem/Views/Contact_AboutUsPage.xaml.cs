using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
   
    /// Allows admins to edit company contact information
  
    public partial class Contact_AboutUsPage : Page
    {
        private readonly User _currentUser;

        // Kept beside the database
        private static readonly string InfoPath = Path.Combine(AppDbContext.DataFolder, "company-info.json");

        public Contact_AboutUsPage(User currentUser)
        {
            _currentUser = currentUser;
            InitializeComponent();

            // Only show edit buttons for admin users
            if (_currentUser.Role != "Admin")
            {
                EditModeButton.Visibility = Visibility.Collapsed;
                SaveModeButton.Visibility = Visibility.Collapsed;
            }

            LoadInfo();
        }

        private void LoadInfo()
        {
            var info = new CompanyInfo();

            try
            {
                info = CompanyInfo.Load(InfoPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"The saved contact details couldn't be read, so the original ones are showing. {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }

            TitleText.Text = info.AnnouncementTitle;
            ContextText.Text = info.Announcement;
            SupportEmailDisplay.Text = info.SupportEmail;
            AdminEmailDisplay.Text = info.AdminEmail;
            SupportNumberDisplay.Text = info.SupportNumber;
            CompanyNameDisplay.Text = info.CompanyName;
            AddressDisplay.Text = info.Address;
            BusinessDisplay.Text = info.Business;
            EmailDisplay.Text = info.Email;
            ContactDisplay.Text = info.ContactNumber;
        }

    
        /// Enables edit mode for admin users
        
        private void EditMode(object sender, RoutedEventArgs e)
        {
            // Hiding Edit Button and Showing Save Button
            EditModeButton.Visibility = Visibility.Collapsed;
            SaveModeButton.Visibility = Visibility.Visible;
            CancelModeButton.Visibility = Visibility.Visible;

            // Enabling Edit Mode
            ToggleEditMode(true);
        }

        /// Leaves edit mode without keeping any of the changes

        private void CancelMode(object sender, RoutedEventArgs e)
        {
            SaveModeButton.Visibility = Visibility.Collapsed;
            CancelModeButton.Visibility = Visibility.Collapsed;
            EditModeButton.Visibility = Visibility.Visible;
            ToggleEditMode(false);
        }

        
        /// Validates phone numbers to ensure they contain only numbers, hyphens, and spaces
       
        private bool ValidatePhoneNumber(string phoneNumber)
        {
            // Allow empty phone numbers
            if (string.IsNullOrWhiteSpace(phoneNumber))
                return true;

            // Regex pattern: only digits, spaces, hyphens, and parentheses
            // This allows formats like: 0800-123-456, (03) 123 4567, 021 123 4567, etc.
            return Regex.IsMatch(phoneNumber, @"^[\d\s\-\(\)]+$");
        }

       
        private void SaveMode(object sender, RoutedEventArgs e)
        {
            // Validate phone numbers before saving
            if (!ValidatePhoneNumber(SupportNumberEditBox.Text))
            {
                MessageBox.Show(
                    "Support Number can only contain numbers, spaces, hyphens, and parentheses.\nLetters and special characters are not allowed.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            if (!ValidatePhoneNumber(ContactEdit.Text))
            {
                MessageBox.Show(
                    "Contact Number can only contain numbers, spaces, hyphens, and parentheses.\nLetters and special characters are not allowed.",
                    "Validation Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
                return;
            }

            // Save the new values from textboxes, then show them in the textblocks
            var info = new CompanyInfo
            {
                AnnouncementTitle = TitleEdit.Text.Trim(),
                Announcement = ContextEdit.Text.Trim(),
                SupportEmail = SupportEmailEditBox.Text.Trim(),
                AdminEmail = SupportAdminEditlBox.Text.Trim(),
                SupportNumber = SupportNumberEditBox.Text.Trim(),
                CompanyName = CompanyNameEdit.Text.Trim(),
                Address = AddressDisplayEdit.Text.Trim(),
                Business = BusinessEdit.Text.Trim(),
                Email = EmailEdit.Text.Trim(),
                ContactNumber = ContactEdit.Text.Trim()
            };

            try
            {
                info.Save(InfoPath);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Error saving contact information: {ErrorLog.Write(ex)}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            LoadInfo();

            // Hiding Save Button and Showing Edit Button
            SaveModeButton.Visibility = Visibility.Collapsed;
            CancelModeButton.Visibility = Visibility.Collapsed;
            EditModeButton.Visibility = Visibility.Visible;

            // Disabling Edit Mode
            ToggleEditMode(false);

            // Show success message
            MessageBox.Show(
                "Contact information updated successfully!",
                "Success",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }

     
        private void ToggleEditMode(bool isEditing)
        {
            // For each section its toggle between visible textblock and collapsed textbox
            TitleText.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            TitleEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            TitleEdit.Text = TitleText.Text;

            ContextText.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            ContextEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            ContextEdit.Text = ContextText.Text;

            SupportEmailDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            SupportEmailEditBox.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            SupportEmailEditBox.Text = SupportEmailDisplay.Text;

            AdminEmailDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            SupportAdminEditlBox.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            SupportAdminEditlBox.Text = AdminEmailDisplay.Text;

            SupportNumberDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            SupportNumberEditBox.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            SupportNumberEditBox.Text = SupportNumberDisplay.Text;

            CompanyNameDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            CompanyNameEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            CompanyNameEdit.Text = CompanyNameDisplay.Text;

            AddressDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            AddressDisplayEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            AddressDisplayEdit.Text = AddressDisplay.Text;

            BusinessDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            BusinessEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            BusinessEdit.Text = BusinessDisplay.Text;

            EmailDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            EmailEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            EmailEdit.Text = EmailDisplay.Text;

            ContactDisplay.Visibility = isEditing ? Visibility.Collapsed : Visibility.Visible;
            ContactEdit.Visibility = isEditing ? Visibility.Visible : Visibility.Collapsed;
            ContactEdit.Text = ContactDisplay.Text;
        }

      
        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            string helpMessage = "This page displays company contact information and support details.\n\n";

            if (_currentUser.Role == "Admin")
            {
                helpMessage += "Admin Features:\n" +
                    "- Click 'Edit' to modify company information\n" +
                    "- Update announcements, contact details, and company info\n" +
                    "- Phone numbers can only contain numbers, spaces, hyphens, and parentheses\n" +
                    "- Click 'Save' when finished to update the information for everyone\n\n";
            }

            helpMessage += "Contact Information:\n" +
                "- Support Email: For general employee support\n" +
                "- Admin Email: For administrative inquiries\n" +
                "- Support Number: Phone support line\n\n" +
                "Company Information:\n" +
                "- View company details and contact information\n" +
                "- All staff can view this information";

            MessageBox.Show(
                helpMessage,
                "Contact/About Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information
            );
        }
    }
}
