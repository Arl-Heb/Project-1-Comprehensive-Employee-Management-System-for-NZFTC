using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// Staff claim back money they spent on work, and admins approve or reject the claims.
    /// Works the same way as the Leave page.
    /// </summary>
    public partial class ExpensesPage : Page
    {
        private static readonly string[] Categories =
        {
            "Travel", "Parking and fuel", "Meals", "Equipment", "Training", "Phone and internet", "Other"
        };

        private readonly User _currentUser;
        private string? _receiptPath; // The file picked for the new claim

        public ExpensesPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;

            CategoryCombo.ItemsSource = Categories;
            SpentOnPicker.DisplayDateEnd = DateTime.Today;
            ReceiptRuleText.Text = $"PDF, JPG or PNG. Needed for anything over {ExpenseRules.ReceiptNeededOver:C0}.";

            if (IsAdmin)
            {
                IntroText.Text = "Approve or reject claims from the whole company, and make your own.";
                ExpenseTabs.SelectedItem = AllClaimsTab;
            }
            else
            {
                ExpenseTabs.Items.Remove(AllClaimsTab);
            }

            LoadClaims();
        }

        private bool IsAdmin => _currentUser.Role == "Admin";

        /// <summary>Goes straight to one claim, for when a notification about it is clicked.</summary>
        public void OpenClaim(int? id)
        {
            if (TableRows.Pick<ExpenseClaim>(MyClaimsGrid, c => c.Id == id) || !IsAdmin)
                ExpenseTabs.SelectedItem = MyClaimsTab;
            else
                TableRows.Pick<ExpenseClaim>(AllClaimsGrid, c => c.Id == id);
        }

        private void LoadClaims()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    var mine = db.ExpenseClaims
                        .Where(c => c.EmployeeId == _currentUser.EmployeeId)
                        .OrderByDescending(c => c.RequestDate)
                        .ToList();
                    MyClaimsGrid.ItemsSource = mine;

                    var thisYear = mine.Where(c => c.SpentOn.Year == DateTime.Today.Year).ToList();
                    WaitingTotalText.Text = thisYear.Where(c => c.Status == "Pending").Sum(c => c.Amount).ToString("C");
                    ApprovedTotalText.Text = thisYear.Where(c => c.Status == "Approved").Sum(c => c.Amount).ToString("C");

                    if (IsAdmin)
                    {
                        // Claims that need an answer come first
                        AllClaimsGrid.ItemsSource = db.ExpenseClaims
                            .Include(c => c.Employee)
                            .OrderBy(c => c.Status == "Pending" ? 0 : 1)
                            .ThenByDescending(c => c.RequestDate)
                            .ToList();
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("loading claims", ex);
            }
        }

        #region Making a claim

        private void AttachReceipt_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose a receipt",
                Filter = "Receipts (*.pdf;*.jpg;*.jpeg;*.png)|*.pdf;*.jpg;*.jpeg;*.png"
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                if (Receipts.Problem(dialog.FileName) is string problem)
                {
                    MessageBox.Show(problem, "Receipt", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                SetReceipt(dialog.FileName);
            }
            catch (IOException ex)
            {
                ShowError("opening the receipt", ex);
            }
        }

        private void RemoveReceipt_Click(object sender, RoutedEventArgs e) => SetReceipt(null);

        private void SetReceipt(string? path)
        {
            _receiptPath = path;
            ReceiptNameText.Text = path == null ? "" : Path.GetFileName(path);
            AttachButton.Content = path == null ? "Attach receipt" : "Choose another";
            RemoveReceiptButton.Visibility = path == null ? Visibility.Collapsed : Visibility.Visible;
        }

        private void SendClaim_Click(object sender, RoutedEventArgs e)
        {
            string? problem = ExpenseRules.Problem(
                CategoryCombo.SelectedItem as string,
                AmountTextBox.Text,
                SpentOnPicker.SelectedDate,
                DescriptionTextBox.Text,
                _receiptPath != null,
                DateTime.Today);

            ProblemText.Text = problem;
            ProblemText.Visibility = problem == null ? Visibility.Collapsed : Visibility.Visible;
            if (problem != null)
                return;

            var claim = new ExpenseClaim
            {
                EmployeeId = _currentUser.EmployeeId,
                Category = (string)CategoryCombo.SelectedItem,
                Amount = ExpenseRules.ReadAmount(AmountTextBox.Text)!.Value,
                SpentOn = SpentOnPicker.SelectedDate!.Value,
                Description = DescriptionTextBox.Text.Trim(),
                Status = "Pending",
                RequestDate = DateTime.Now
            };

            try
            {
                if (_receiptPath != null)
                    claim.ReceiptFile = Receipts.Keep(_receiptPath);

                using (var db = new AppDbContext())
                {
                    db.ExpenseClaims.Add(claim);
                    db.SaveChanges();
                }
            }
            catch (Exception ex)
            {
                // Don't leave a receipt behind for a claim that was never saved
                Receipts.Delete(claim.ReceiptFile);
                ShowError("sending the claim", ex);
                return;
            }

            MessageBox.Show(
                $"Your claim for {claim.Amount:C} has been sent.\n\nThe bell at the top will tell you when it's been answered.",
                "Claim Sent",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            CategoryCombo.SelectedIndex = -1;
            AmountTextBox.Clear();
            SpentOnPicker.SelectedDate = null;
            DescriptionTextBox.Clear();
            SetReceipt(null);
            LoadClaims();
        }

        private void CancelClaim_Click(object sender, RoutedEventArgs e)
        {
            if (MyClaimsGrid.SelectedItem is not ExpenseClaim selected)
            {
                AskToPickOne();
                return;
            }
            if (selected.Status != "Pending")
            {
                ShowAlreadyAnswered(selected.Status);
                return;
            }

            var answer = MessageBox.Show(
                $"Cancel your {selected.Amount:C} claim?",
                "Cancel Claim",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (answer != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new AppDbContext())
                {
                    // Get a fresh copy, in case an admin has just answered it
                    var claim = db.ExpenseClaims.Find(selected.Id);
                    if (claim != null && claim.Status != "Pending")
                    {
                        ShowAlreadyAnswered(claim.Status);
                    }
                    else if (claim != null)
                    {
                        db.ExpenseClaims.Remove(claim);
                        db.SaveChanges();
                        Receipts.Delete(claim.ReceiptFile);
                    }
                }
            }
            catch (Exception ex)
            {
                ShowError("cancelling the claim", ex);
            }

            LoadClaims();
        }

        #endregion

        #region Answering claims (Admin)

        private void Approve_Click(object sender, RoutedEventArgs e) => Answer("Approved");

        private void Reject_Click(object sender, RoutedEventArgs e) => Answer("Rejected");

        private void Answer(string status)
        {
            if (AllClaimsGrid.SelectedItem is not ExpenseClaim selected)
            {
                AskToPickOne();
                return;
            }
            if (selected.Status != "Pending")
            {
                ShowAlreadyAnswered(selected.Status);
                return;
            }

            string note = AdminNoteTextBox.Text.Trim();
            if (status == "Rejected" && note.Length == 0)
            {
                MessageBox.Show(
                    "Please write a note saying why, so they know what to fix.",
                    "Note Needed",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                AdminNoteTextBox.Focus();
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                {
                    // Nobody signs off their own money, unless they are the only admin there is
                    bool isOwn = selected.EmployeeId == _currentUser.EmployeeId;
                    if (isOwn && db.Users.Any(u => u.Role == "Admin" && u.Id != _currentUser.Id && u.IsActive && u.Employee!.IsActive))
                    {
                        MessageBox.Show(
                            "This is your own claim, so another admin needs to answer it.",
                            "Your Own Claim",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
                        return;
                    }

                    var claim = db.ExpenseClaims.Find(selected.Id);
                    if (claim == null || claim.Status != "Pending")
                    {
                        ShowAlreadyAnswered(claim?.Status ?? "Cancelled");
                        LoadClaims();
                        return;
                    }

                    var answer = MessageBox.Show(
                        $"{(status == "Approved" ? "Approve" : "Reject")} this claim?\n\n" +
                        $"{selected.Employee?.FullName}: {claim.Amount:C} for {claim.Category.ToLower()}\n{claim.Description}",
                        status == "Approved" ? "Approve Claim" : "Reject Claim",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Question);
                    if (answer != MessageBoxResult.Yes)
                        return;

                    claim.Status = status;
                    claim.AdminNote = note.Length == 0 ? null : note;
                    claim.HandledByUserId = _currentUser.Id;
                    claim.HandledDate = DateTime.Now;
                    db.SaveChanges();
                }

                AdminNoteTextBox.Clear();
                LoadClaims();
            }
            catch (Exception ex)
            {
                ShowError("answering the claim", ex);
            }
        }

        #endregion

        private void ViewReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: ExpenseClaim claim })
                return;

            string? path = Receipts.Find(claim.ReceiptFile);
            if (path == null)
            {
                MessageBox.Show(
                    "The receipt file isn't in the Receipts folder any more.",
                    "Receipt Missing",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Opens in whatever this computer uses for PDFs and pictures
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                ShowError("opening the receipt", ex);
            }
        }

        private static void AskToPickOne() =>
            MessageBox.Show("Please select a claim from the table first.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);

        private static void ShowAlreadyAnswered(string status) =>
            MessageBox.Show(
                $"This claim has already been {status.ToLower()}.",
                "Already Answered",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

        private static void ShowError(string doing, Exception ex) =>
            MessageBox.Show($"Error {doing}: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Making a claim:\n" +
                "- Fill in what you bought, how much it was and when\n" +
                $"- Attach a receipt for anything over {ExpenseRules.ReceiptNeededOver:C0}\n" +
                "- Claims have to be made within a year\n\n" +
                "After you send it:\n" +
                "- 'My Claims' shows how it's going, with any note from the admin\n" +
                "- You can cancel a claim while it is still pending" +
                (IsAdmin
                    ? "\n\nAnswering claims:\n" +
                      "- Select a claim under 'All Claims', look at the receipt, then approve or reject it\n" +
                      "- If there is another admin, they need to answer your own claims"
                    : ""),
                "Expenses Help",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }
}
