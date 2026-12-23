using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using MaterialDesignThemes.Wpf;

namespace NZFTC_EmployeeSystem.Views
{
    /// <summary>
    /// The search box that opens over the page with Ctrl+K. The window hands it everything
    /// this person is allowed to open, and SearchMatch picks what fits.
    /// </summary>
    public partial class QuickSearch : UserControl
    {
        private const int MostResults = 8;

        private IReadOnlyList<Result> _everything = Array.Empty<Result>();
        private IInputElement? _focusBefore;

        public QuickSearch() => InitializeComponent();

        /// <param name="OtherWords">Not shown, but typing them finds it too</param>
        public record Result(string Kind, PackIconKind Icon, string Title, string Detail, string OtherWords, Action Open);

        public void Open(IReadOnlyList<Result> everything)
        {
            if (IsVisible)
                return;

            _everything = everything;
            _focusBefore = Keyboard.FocusedElement;
            SearchBox.Clear();
            ShowResults();
            Visibility = Visibility.Visible;
            Dispatcher.BeginInvoke(() => SearchBox.Focus(), DispatcherPriority.Input);
        }

        private void Close()
        {
            Visibility = Visibility.Collapsed;
            _focusBefore?.Focus();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ShowResults();

        private void ShowResults()
        {
            string typed = SearchBox.Text;
            var found = SearchMatch.Best(_everything, r => SearchMatch.Score(typed, r.Title, $"{r.Detail} {r.OtherWords}"), MostResults);

            ResultList.ItemsSource = found;
            ResultList.SelectedIndex = found.Count > 0 ? 0 : -1;
            ResultList.Visibility = found.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            NothingText.Visibility = found.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
            NothingText.Text = string.IsNullOrWhiteSpace(typed)
                ? "Try a name, or something you want to do like \"payslip\" or \"time off\"."
                : $"Nothing fits \"{typed.Trim()}\".";
        }

        private void Search_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            switch (e.Key)
            {
                case Key.Escape: Close(); break;
                case Key.Enter: OpenSelected(); break;
                case Key.Down: Move(1); break;
                case Key.Up: Move(-1); break;
                default: return;
            }
            e.Handled = true;
        }

        // Goes back to the top after the last one
        private void Move(int step)
        {
            int count = ResultList.Items.Count;
            if (count == 0)
                return;

            ResultList.SelectedIndex = (ResultList.SelectedIndex + step + count) % count;
            ResultList.ScrollIntoView(ResultList.SelectedItem);
        }

        private void Result_Click(object sender, MouseButtonEventArgs e)
        {
            ResultList.SelectedItem = ((ListBoxItem)sender).DataContext;
            OpenSelected();
        }

        private void OpenSelected()
        {
            if (ResultList.SelectedItem is not Result result)
                return;

            Close();
            result.Open();
        }

        private void Shade_MouseLeftButtonDown(object sender, MouseButtonEventArgs e) => Close();
    }
}
