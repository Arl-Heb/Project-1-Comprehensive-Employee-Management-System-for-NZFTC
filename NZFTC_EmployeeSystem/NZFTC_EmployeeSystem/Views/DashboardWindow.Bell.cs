using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    // The bell at the top of the window, the panel it opens and the pop-up in the corner.
    // ActivityRecorder and Reminders write the notices, and clicking one opens what it's about.
    public partial class DashboardWindow
    {
        private readonly DispatcherTimer _bellTimer = new() { Interval = TimeSpan.FromSeconds(20) };
        private readonly DispatcherTimer _popUpTimer = new() { Interval = TimeSpan.FromSeconds(8) };

        private int _newestNoticeSeen;
        private DateTime _remindedOn;
        private Notice? _popUpNotice; // Empty when the pop-up is about more than one

        private void StartBell()
        {
            Notifications.Chosen += OpenNotice;
            Notifications.Changed += CountUnreadNotices;

            // Someone else may be using the same database, so keep looking
            _bellTimer.Tick += (_, _) => LookForNotices();
            _popUpTimer.Tick += (_, _) => HidePopUp();
            Closed += (_, _) => { _bellTimer.Stop(); _popUpTimer.Stop(); };

            Loaded += (_, _) => { LookForNotices(); _bellTimer.Start(); };
        }

        private void LookForNotices()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    var board = new NoticeBoard(db, _currentUser.Id);

                    // At sign-in, and again if the app is left open overnight
                    if (_remindedOn != DateTime.Today)
                    {
                        _remindedOn = DateTime.Today;
                        board.ForgetOld(DateTime.Today);
                        Reminders.Run(db, _currentUser, DateTime.Today);
                    }

                    // The first look finds everything unread, including ones from other days
                    string word = _newestNoticeSeen == 0 ? "unread" : "new";
                    var unread = board.UnreadSince(_newestNoticeSeen);
                    _newestNoticeSeen = Math.Max(_newestNoticeSeen, board.NewestId());
                    if (unread.Count == 0)
                        return;

                    ShowUnreadCount(board.CountUnread());
                    Notifications.Refresh();

                    if (!Notifications.IsOpen && board.Settings().ShowPopUps)
                        ShowPopUp(unread, word);
                }
            }
            catch (Exception ex)
            {
                // Not worth interrupting anyone over. It's tried again soon
                ErrorLog.Write(ex);
            }
        }

        private void CountUnreadNotices()
        {
            try
            {
                using (var db = new AppDbContext())
                    ShowUnreadCount(new NoticeBoard(db, _currentUser.Id).CountUnread());
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
            }
        }

        private void ShowUnreadCount(int unread)
        {
            BellCountText.Text = unread > 99 ? "99+" : unread.ToString();
            BellCount.Visibility = unread > 0 ? Visibility.Visible : Visibility.Collapsed;
            BellButton.ToolTip = unread == 0 ? "Notifications" : $"Notifications ({unread} unread)";
        }

        private void Bell_Click(object sender, RoutedEventArgs e)
        {
            HidePopUp();
            Notifications.Open(_currentUser);
        }

        #region The pop-up

        private void ShowPopUp(List<Notice> notices, string word)
        {
            var newest = notices[0];
            _popUpNotice = notices.Count == 1 ? newest : null;
            PopUpIcon.Kind = notices.Count == 1 ? NotificationPanel.IconFor(newest) : PackIconKind.BellOutline;
            PopUpTitle.Text = notices.Count == 1 ? $"1 {word} notification" : $"{notices.Count} {word} notifications";
            PopUpText.Text = notices.Count == 1 ? newest.Text : $"The latest: {newest.Text}";
            PopUp.Visibility = Visibility.Visible;

            _popUpTimer.Stop();
            _popUpTimer.Start();
        }

        private void HidePopUp()
        {
            _popUpTimer.Stop();
            PopUp.Visibility = Visibility.Collapsed;
        }

        // It waits while the mouse is on it, so it can't disappear half way through reading
        private void PopUp_MouseEnter(object sender, MouseEventArgs e) => _popUpTimer.Stop();

        private void PopUp_MouseLeave(object sender, MouseEventArgs e)
        {
            if (PopUp.IsVisible)
                _popUpTimer.Start();
        }

        private void PopUpClose_Click(object sender, RoutedEventArgs e) => HidePopUp();

        private void PopUpOpen_Click(object sender, RoutedEventArgs e)
        {
            HidePopUp();
            if (_popUpNotice == null)
            {
                Notifications.Open(_currentUser);
                return;
            }

            try
            {
                using (var db = new AppDbContext())
                    new NoticeBoard(db, _currentUser.Id).SetRead(_popUpNotice.Id, true);
            }
            catch (Exception ex)
            {
                ErrorLog.Write(ex);
            }
            OpenNotice(_popUpNotice);
        }

        #endregion

        // Admins have their own versions of some pages, and trainers don't have all of them
        private void OpenNotice(Notice notice)
        {
            bool isAdmin = _currentUser.Role == "Admin";
            bool isEmployee = _currentUser.Role == "Employee";
            var click = new RoutedEventArgs();

            try
            {
                switch (notice.Page)
                {
                    case "Leave" when isAdmin || isEmployee:
                        var leave = new LeavePage(_currentUser);
                        leave.OpenRequest(notice.AboutId);
                        ShowPage(leave, isAdmin ? "Leave Management" : "Leave", isAdmin ? "LeaveManagement" : "Leave");
                        break;
                    case "Expenses":
                        var expenses = new ExpensesPage(_currentUser);
                        expenses.OpenClaim(notice.AboutId);
                        ShowPage(expenses, "Expenses", "Expenses");
                        break;
                    case "Grievances" when isAdmin || isEmployee:
                        var grievances = new GrievancesPage(_currentUser);
                        grievances.OpenGrievance(notice.AboutId);
                        ShowPage(grievances, isAdmin ? "Grievances" : "Grievance", isAdmin ? "Grievances" : "Grievance");
                        break;
                    case "Training" when isEmployee:
                        var training = new MyTrainingPage(_currentUser);
                        training.OpenTraining(notice.AboutId);
                        ShowPage(training, "My Training", "MyTraining");
                        break;
                    case "Training": ManageEmployees_Click(this, click); break;
                    case "Pay" when isAdmin: Payroll_Click(this, click); break;
                    case "Pay" when isEmployee: MyPay_Click(this, click); break;
                    case "News": News_Click(this, click); break;
                    case "Holidays": Holidays_Click(this, click); break;
                    case "Account": Account_Click(this, click); break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening the notification: {ErrorLog.Write(ex)}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowPage(System.Windows.Controls.Page page, string title, string menuButton)
        {
            ContentFrame.Navigate(page);
            PageTitleText.Text = title;
            SetActiveButton(menuButton);
        }
    }
}
