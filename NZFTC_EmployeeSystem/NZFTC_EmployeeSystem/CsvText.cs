using System.Text.RegularExpressions;

namespace NZFTC_EmployeeSystem
{
    // Makes a value safe to put inside a quoted CSV field.
    // Quotes are doubled so a " in someone's notes doesn't break the row, and
    // values starting with = + - @ get a leading apostrophe so Excel shows them
    // as text instead of running them as a formula. Phone numbers like +64 21 ...
    // are left alone since they can't run anything.
    public static class CsvText
    {
        public static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            string text = value.Replace("\r\n", " ").Replace("\n", " ").Replace("\r", " ");

            bool looksLikeNumber = Regex.IsMatch(text, @"^[+-]?[0-9 ()-]+$");
            if ("=+-@\t".IndexOf(text[0]) >= 0 && !looksLikeNumber)
                text = "'" + text;

            return text.Replace("\"", "\"\"");
        }
    }
}
