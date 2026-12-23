using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using NZFTC_EmployeeSystem.Data;

namespace NZFTC_EmployeeSystem.Views
{
    // The bell at the top of the window. ActivityRecorder writes the messages,
    // and clicking one opens the page it is about.
    public partial class DashboardWindow
    {
        private const int NoticesShown = 20;

        private DispatcherTimer? _bellTimer;

        // Someone else may be using the same database, so look again every minute
        private void StartBell()
        {
            _bellTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _bellTimer.Tick += (_, _) => CountUnreadNotices();
            _bellTimer.Start();
            Closed += (_, _) => _bellTimer.Stop();
        }

        private void CountUnreadNotices()
        {
            try
            {
                using (var db = new AppDbContext())
                {
                    int unread = db.Notices.Count(n => n.UserId == _currentUser.Id && !n.IsRead);
                    BellCountText.Text = unread > 99 ? "99+" : unread.ToString();
                    BellCount.Visibility = unread > 0 ? Visibility.Visible : Visibility.Collapsed;
                }
            }
            catch (Exception ex)
            {
                // Not worth interrupting anyone over. The count is tried again soon
                ErrorLog.Write(ex);
            }
        }

        private void Bell_Click(object sender, RoutedEventArgs e)
        {
            LoadNotices();
            BellPopup.IsOpen = true;
        }

        private void LoadNotices()
        {
            using (var db = new AppDbContext())
            {
                var notices = db.Notices
                    .Where(n => n.UserId == _currentUser.Id)
                    .OrderByDescending(n => n.Id)
                    .Take(NoticesShown)
                    .ToList()
                    .Select(n => new NoticeRow(n.Id, n.Text, n.Page, TimeAgo.InWords(n.CreatedDate, DateTime.Now), n.IsRead))
                    .ToList();

                NoticeList.ItemsSource = notices;
                NoNoticesText.Visibility = notices.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                ReadAllButton.Visibility = notices.Any(n => !n.IsRead) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void Notice_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button { DataContext: NoticeRow notice })
                return;

            MarkRead(notice.Id);
            BellPopup.IsOpen = false;
            OpenPage(notice.Page);
        }

        private void ReadAll_Click(object sender, RoutedEventArgs e)
        {
            MarkRead(null);
            LoadNotices();
        }

        // One message, or all of them when there is no id
        private void MarkRead(int? noticeId)
        {
            using (var db = new AppDbContext())
            {
                foreach (var notice in db.Notices.Where(n => n.UserId == _currentUser.Id && !n.IsRead && (noticeId == null || n.Id == noticeId)))
                    notice.IsRead = true;
                db.SaveChanges();
            }
            CountUnreadNotices();
        }

        // Admins have their own versions of some pages, and trainers don't have all of them
        private void OpenPage(string page)
        {
            bool isAdmin = _currentUser.Role == "Admin";
            bool isEmployee = _currentUser.Role == "Employee";
            var click = new RoutedEventArgs();

            switch (page)
            {
                case "News": News_Click(this, click); break;
                case "Expenses" when isAdmin: Expenses_Click(this, click); break;
                case "Expenses":
                    // Messages about claims are about ones already made, so go straight to them
                    Expenses_Click(this, click);
                    ContentFrame.Navigate(new ExpensesPage(_currentUser, openMyClaims: true));
                    break;
                case "Leave" when isAdmin: LeaveManagement_Click(this, click); break;
                case "Leave" when isEmployee: Leave_Click(this, click); break;
                case "Pay" when isAdmin: Payroll_Click(this, click); break;
                case "Pay" when isEmployee: MyPay_Click(this, click); break;
                case "Grievances" when isAdmin: Grievances_Click(this, click); break;
                case "Grievances" when isEmployee: Grievance_Click(this, click); break;
                case "Training" when isEmployee: MyTraining_Click(this, click); break;
                case "Training": ManageEmployees_Click(this, click); break;
            }
        }

        public record NoticeRow(int Id, string Text, string Page, string When, bool IsRead);
    }
}
