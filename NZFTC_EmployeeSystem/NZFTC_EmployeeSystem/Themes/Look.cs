using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using MaterialDesignThemes.Wpf;

namespace NZFTC_EmployeeSystem.Themes
{
    /// <summary>
    /// Extra properties the shared styles read, so a page can write
    /// look:Look.Icon="Home" or look:Look.Hint="Search by name".
    /// </summary>
    public static class Look
    {
        public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
            "Icon", typeof(PackIconKind?), typeof(Look), new PropertyMetadata(null));

        public static PackIconKind? GetIcon(DependencyObject target) => (PackIconKind?)target.GetValue(IconProperty);
        public static void SetIcon(DependencyObject target, PackIconKind? value) => target.SetValue(IconProperty, value);

        public static readonly DependencyProperty HintProperty = DependencyProperty.RegisterAttached(
            "Hint", typeof(string), typeof(Look), new PropertyMetadata(string.Empty));

        public static string GetHint(DependencyObject target) => (string)target.GetValue(HintProperty);
        public static void SetHint(DependencyObject target, string value) => target.SetValue(HintProperty, value);
    }

    /// <summary>Turns "Sarah Wilson" into "SW" for the picture circles.</summary>
    public class InitialsConverter : IValueConverter
    {
        public static string From(string? name)
        {
            var words = (name ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) return "?";
            var letters = words.Length == 1 ? words[0][..1] : words[0][..1] + words.Last()[..1];
            return letters.ToUpper(CultureInfo.CurrentCulture);
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => From(value as string);

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }

    /// <summary>The database stores "InProgress"; people should read "In Progress".</summary>
    public class StatusTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            value as string == "InProgress" ? "In Progress" : value ?? "";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
