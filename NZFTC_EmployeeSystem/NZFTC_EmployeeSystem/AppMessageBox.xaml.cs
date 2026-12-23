// Every MessageBox.Show in the app now opens this window instead of the plain Windows one
global using MessageBox = NZFTC_EmployeeSystem.AppMessageBox;

using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MaterialDesignThemes.Wpf;

namespace NZFTC_EmployeeSystem
{
    /// <summary>
    /// A message window that matches the rest of the app.
    /// Show takes the same arguments as the Windows MessageBox.
    /// </summary>
    public partial class AppMessageBox : Window
    {
        private MessageBoxResult _result;

        private AppMessageBox(string text, string title, MessageBoxButton buttons, MessageBoxImage image)
        {
            InitializeComponent();
            Title = title;
            TitleText.Text = title;
            ShowIcon(image);
            ShowText(text);
            AddButtons(buttons);
        }

        public static MessageBoxResult Show(
            string text,
            string title = "NZFTC Employee System",
            MessageBoxButton buttons = MessageBoxButton.OK,
            MessageBoxImage image = MessageBoxImage.None)
        {
            var window = new AppMessageBox(text, title, buttons, image);
            var owner = Application.Current?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive && w != window);

            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            window.ShowDialog();
            return window._result;
        }

        private void ShowIcon(MessageBoxImage image)
        {
            var (kind, colour, wash) = image switch
            {
                MessageBoxImage.Error => (PackIconKind.Close, "Bad", "BadWash"),
                MessageBoxImage.Warning => (PackIconKind.ExclamationThick, "Waiting", "WaitingWash"),
                MessageBoxImage.Question => (PackIconKind.Help, "BlueDark", "BlueWash"),
                _ => (PackIconKind.InformationVariant, "BlueDark", "BlueWash")
            };

            MessageIcon.Kind = kind;
            MessageIcon.Foreground = (Brush)FindResource(colour);
            IconCircle.Background = (Brush)FindResource(wash);
        }

        // Help texts are written as plain lines: headings end with a colon or are in
        // capitals, and list lines start with a bullet. Lay each kind out properly.
        private void ShowText(string text)
        {
            foreach (var rawLine in text.Replace("\r", "").Trim().Split('\n'))
            {
                var line = rawLine.Trim();

                if (line.Length == 0)
                {
                    MessagePanel.Children.Add(new Border { Height = 10 });
                }
                else if (line[0] is '•' or '-' && line.Length > 2)
                {
                    var row = new DockPanel { Margin = new Thickness(4, 2, 0, 2) };
                    var dot = Line("•");
                    dot.Width = 16;
                    dot.Foreground = (Brush)FindResource("Blue");
                    row.Children.Add(dot);
                    row.Children.Add(Line(line[1..].Trim()));
                    MessagePanel.Children.Add(row);
                }
                else
                {
                    var block = Line(line);
                    bool isHeading = line.Length < 60 &&
                        (line.EndsWith(':') || (line.Any(char.IsLetter) && line == line.ToUpper()));
                    if (isHeading)
                        block.FontWeight = FontWeights.SemiBold;
                    MessagePanel.Children.Add(block);
                }
            }
        }

        private static TextBlock Line(string text) => new TextBlock
        {
            Text = text,
            FontSize = 14.5,
            LineHeight = 21,
            TextWrapping = TextWrapping.Wrap
        };

        private void AddButtons(MessageBoxButton buttons)
        {
            switch (buttons)
            {
                case MessageBoxButton.OKCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel, isMain: false, isCancel: true);
                    AddButton("OK", MessageBoxResult.OK, isMain: true);
                    break;
                case MessageBoxButton.YesNo:
                    AddButton("No", MessageBoxResult.No, isMain: false, isCancel: true);
                    AddButton("Yes", MessageBoxResult.Yes, isMain: true);
                    break;
                case MessageBoxButton.YesNoCancel:
                    AddButton("Cancel", MessageBoxResult.Cancel, isMain: false, isCancel: true);
                    AddButton("No", MessageBoxResult.No, isMain: false);
                    AddButton("Yes", MessageBoxResult.Yes, isMain: true);
                    break;
                default:
                    AddButton("OK", MessageBoxResult.OK, isMain: true, isCancel: true);
                    break;
            }
        }

        private void AddButton(string label, MessageBoxResult result, bool isMain, bool isCancel = false)
        {
            var button = new Button
            {
                Content = label,
                MinWidth = 92,
                Margin = new Thickness(10, 0, 0, 0),
                Style = (Style)FindResource(isMain ? "PrimaryButton" : "SecondaryButton"),
                IsDefault = isMain,
                IsCancel = isCancel
            };
            if (isCancel)
                _result = result; // also what closing with Alt+F4 means
            button.Click += (s, e) =>
            {
                _result = result;
                Close();
            };
            ButtonPanel.Children.Add(button);
        }

        private void Heading_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }
    }
}
