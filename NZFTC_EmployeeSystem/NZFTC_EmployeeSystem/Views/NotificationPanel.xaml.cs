using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// The panel that slides in from the right when the bell is clicked. NoticeBoard does the
    /// reading and saving, and the window decides which page a notification opens.
    /// </summary>
    public partial class NotificationPanel : UserControl
    {
        private const int PageSize = 25;
        private const double ShadeOpacity = 0.35;
        private static readonly TimeSpan SlideTime = TimeSpan.FromMilliseconds(220);

        // What each topic is called, by the name ActivityRecorder uses for it
        private static readonly (string Topic, PackIconKind Icon, string Staff, string Admin)[] Topics =
        {
            ("Leave", PackIconKind.BagSuitcaseOutline, "Answers to your leave requests", "New leave requests, and answers to your own"),
            ("Expenses", PackIconKind.ReceiptTextOutline, "Answers to your claims", "New claims, and answers to your own"),
            ("Pay", PackIconKind.CashMultiple, "New payslips", "New payslips of your own"),
            ("Training", PackIconKind.SchoolOutline, "Training you've been given or had signed off", "Training you've been given or had signed off"),
            ("Grievances", PackIconKind.CommentAlertOutline, "Replies to your grievances", "New grievances, and replies to your own"),
            ("News", PackIconKind.NewspaperVariantOutline, "New posts on the News page", "Posts by other admins"),
            (Notice.Reminder, PackIconKind.ClockOutline, "Holidays and leave coming up, and training left to do", "Holidays coming up, and requests that have waited too long")
        };

        private readonly DispatcherTimer _undoTimer = new() { Interval = TimeSpan.FromSeconds(8) };
        private User? _user;
        private int _howMany = PageSize;
        private List<int> _removed = new();
        private IInputElement? _focusBefore;

        /// <summary>One was clicked, so its page should open.</summary>
        public event Action<Notice>? Chosen;

        /// <summary>Something was read, removed or put back, so the bell's count is out of date.</summary>
        public event Action? Changed;

        public NotificationPanel()
        {
            InitializeComponent();
            _undoTimer.Tick += (_, _) => HideUndo();
        }

        public bool IsOpen { get; private set; }

        public static PackIconKind IconFor(Notice notice) => notice switch
        {
            { Kind: Notice.Reminder } => PackIconKind.ClockOutline,
            { Page: "Account" } => PackIconKind.LockOutline,
            _ => Topics.FirstOrDefault(t => t.Topic == notice.Page) is { Topic: not null } topic ? topic.Icon : PackIconKind.BellOutline
        };

        #region Opening and closing

        public void Open(User user)
        {
            if (IsOpen)
                return;

            _user = user;
            _howMany = PageSize;
            _focusBefore = Keyboard.FocusedElement;
            ShowSettings(false);
            AllChoice.IsChecked = true;
            Load();
            ListScroll.ScrollToTop();

            IsOpen = true;
            Visibility = Visibility.Visible;
            Slide(0, ShadeOpacity);
            Dispatcher.BeginInvoke(() => CloseButton.Focus(), DispatcherPriority.Input);
        }

        public void Close()
        {
            if (!IsOpen)
                return;

            IsOpen = false;
            HideUndo();
            Slide(Drawer.Width, 0);
            _focusBefore?.Focus();
        }

        private void Slide(double x, double shade)
        {
            // Some people turn animations off in Windows, because movement makes them feel ill
            var time = SystemParameters.ClientAreaAnimation ? SlideTime : TimeSpan.Zero;
            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

            var move = new DoubleAnimation(x, time) { EasingFunction = ease };
            move.Completed += (_, _) =>
            {
                if (!IsOpen)
                    Visibility = Visibility.Collapsed;
            };
            DrawerMove.BeginAnimation(TranslateTransform.XProperty, move);
            Shade.BeginAnimation(OpacityProperty, new DoubleAnimation(shade, time));
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private void Shade_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => Close();

        /// <summary>What Esc does: back to the list from the choices, and then closed.</summary>
        public void GoBack()
        {
            if (SettingsView.Visibility == Visibility.Visible)
                CloseSettings_Click(this, new RoutedEventArgs());
            else
                Close();
        }

        #endregion

        #region The list

        /// <summary>Loads the list again if it's showing.</summary>
        public void Refresh()
        {
            if (IsOpen)
                Load();
        }

        private void Load()
        {
            bool unreadOnly = UnreadChoice.IsChecked == true;
            int? focused = NoticeList.IsKeyboardFocusWithin ? RowOf(Keyboard.FocusedElement)?.Notice.Id : null;

            Use("loading your notifications", board =>
            {
                // One more than fits, to know if there are older ones
                var notices = board.Latest(_howMany + 1, unreadOnly);
                int unread = board.CountUnread();
                var now = DateTime.Now;

                var view = new ListCollectionView(notices.Take(_howMany).Select(n => new NoticeRow(n, now)).ToList());
                view.GroupDescriptions!.Add(new PropertyGroupDescription(nameof(NoticeRow.Heading)));
                NoticeList.ItemsSource = view;

                UnreadChoice.Content = unread == 0 ? "Unread" : $"Unread ({unread})";
                ReadAllButton.Visibility = Show(unread > 0);
                OlderButton.Visibility = Show(notices.Count > _howMany);
                ListFooter.Visibility = Show(notices.Any(n => n.IsRead));

                EmptyMessage.Visibility = Show(notices.Count == 0);
                EmptyIcon.Kind = unreadOnly ? PackIconKind.CheckBold : PackIconKind.BellOutline;
                EmptyTitle.Text = unreadOnly ? "You're up to date" : "Nothing here yet";
                EmptyText.Text = unreadOnly
                    ? "You've read everything."
                    : "You'll be told here when something needs you, or when a request of yours is answered.";
            });

            if (focused != null)
                Dispatcher.BeginInvoke(() => FocusRow(focused.Value), DispatcherPriority.Loaded);
        }

        // Loading makes new rows, so someone using the keyboard would lose their place
        private void FocusRow(int id)
        {
            var row = NoticeList.Items.OfType<NoticeRow>().FirstOrDefault(r => r.Notice.Id == id);
            if (row != null && NoticeList.ItemContainerGenerator.ContainerFromItem(row) is UIElement container)
                container.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
            else
                CloseButton.Focus();
        }

        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            // This also runs while the panel is being built
            if (_user == null)
                return;

            _howMany = PageSize;
            Load();
            ListScroll.ScrollToTop();
        }

        private void Older_Click(object sender, RoutedEventArgs e)
        {
            _howMany += PageSize;
            Load();
        }

        private void Notice_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is not NoticeRow row)
                return;

            Change("opening the notification", board => board.SetRead(row.Notice.Id, true));
            Close();
            Chosen?.Invoke(row.Notice);
        }

        private void Notice_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete && RowOf(sender) is NoticeRow row)
            {
                e.Handled = true;
                Remove(row);
            }
        }

        private void SwitchRead_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is NoticeRow row)
                Change("saving that", board => board.SetRead(row.Notice.Id, !row.IsRead));
        }

        private void ReadAll_Click(object sender, RoutedEventArgs e) =>
            Change("saving that", board => board.MarkAllRead());

        private static NoticeRow? RowOf(object sender) => (sender as FrameworkElement)?.DataContext as NoticeRow;

        #endregion

        #region Removing and undo

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (RowOf(sender) is NoticeRow row)
                Remove(row);
        }

        private void Remove(NoticeRow row)
        {
            Change("removing the notification", board => _removed = board.Remove(row.Notice.Id));
            ShowUndo();
        }

        private void RemoveRead_Click(object sender, RoutedEventArgs e)
        {
            Change("removing the notifications", board => _removed = board.RemoveRead());
            ShowUndo();
        }

        private void Undo_Click(object sender, RoutedEventArgs e)
        {
            Change("putting them back", board => board.PutBack(_removed));
            HideUndo();
        }

        private void ShowUndo()
        {
            if (_removed.Count == 0)
                return;

            UndoText.Text = _removed.Count == 1 ? "Notification removed" : $"{_removed.Count} notifications removed";
            UndoBar.Visibility = Visibility.Visible;
            _undoTimer.Stop();
            _undoTimer.Start();

            // The button that was just used is gone, so the keyboard needs somewhere to go
            UndoButton.Focus();
        }

        private void HideUndo()
        {
            _undoTimer.Stop();
            if (UndoButton.IsKeyboardFocused && IsOpen)
                CloseButton.Focus();
            UndoBar.Visibility = Visibility.Collapsed;
            _removed = new List<int>();
        }

        #endregion

        #region Choosing what to hear about

        private void OpenSettings_Click(object sender, RoutedEventArgs e)
        {
            LoadSettings();
            ShowSettings(true);
            BackButton.Focus();
        }

        private void CloseSettings_Click(object sender, RoutedEventArgs e)
        {
            ShowSettings(false);
            CloseButton.Focus();
        }

        private void ShowSettings(bool show)
        {
            SettingsView.Visibility = Show(show);
            ListView.Visibility = Show(!show);
        }

        private void LoadSettings() => Use("loading your choices", board =>
        {
            var settings = board.Settings();
            bool isAdmin = _user!.Role == "Admin";

            TopicList.ItemsSource = Topics
                .Select(t => new TopicRow(t.Topic, isAdmin ? t.Admin : t.Staff, settings.Wants(t.Topic)))
                .ToList();
            PopUpsCheckBox.IsChecked = settings.ShowPopUps;
        });

        private void Topic_Click(object sender, RoutedEventArgs e)
        {
            if (sender is CheckBox { DataContext: TopicRow topic } box)
                SaveSettings(settings => settings.Set(topic.Title, box.IsChecked == true));
        }

        private void PopUps_Click(object sender, RoutedEventArgs e) =>
            SaveSettings(settings => settings.ShowPopUps = PopUpsCheckBox.IsChecked == true);

        private void SaveSettings(Action<NoticeSettings> change) => Use("saving your choice", board =>
        {
            var settings = board.Settings();
            change(settings);
            board.Save(settings);
        });

        #endregion

        private void Change(string doing, Action<NoticeBoard> change)
        {
            Use(doing, change);
            Load();
            Changed?.Invoke();
        }

        private void Use(string doing, Action<NoticeBoard> work)
        {
            try
            {
                using (var db = new AppDbContext())
                    work(new NoticeBoard(db, _user!.Id));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error {doing}: {ErrorLog.Write(ex)}", "Database Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static Visibility Show(bool show) => show ? Visibility.Visible : Visibility.Collapsed;

        public class NoticeRow
        {
            public NoticeRow(Notice notice, DateTime now)
            {
                Notice = notice;
                Heading = NoticeBoard.DayHeading(notice.CreatedDate, now);
                When = TimeAgo.InWords(notice.CreatedDate, now);
            }

            public Notice Notice { get; }
            public string Text => Notice.Text;
            public bool IsRead => Notice.IsRead;
            public bool IsReminder => Notice.Kind == Models.Notice.Reminder;
            public PackIconKind Icon => IconFor(Notice);
            public string Heading { get; }
            public string When { get; }
            public string SpokenText => $"{(IsRead ? "" : "Unread. ")}{(IsReminder ? "Reminder. " : "")}{Text}. {When}";
        }

        public record TopicRow(string Title, string About, bool Wanted);
    }
}
