using System;
using System.IO;

namespace NZFTC_EmployeeSystem
{
    // Keeps technical error details out of the pop-ups. The full exception goes
    // to %LOCALAPPDATA%\NZFTC\error.log and the user is told where to find it.
    public static class ErrorLog
    {
        public static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NZFTC",
            "error.log");

        public static string Write(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex}{Environment.NewLine}{Environment.NewLine}");
            }
            catch
            {
                // Logging must never cause a second error
            }

            return "something went wrong (details are in the error log)";
        }
    }
}
