using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Asks where to save a CSV file, writes it and says how it went.</summary>
    public static class CsvExport
    {
        public static void Save(string fileName, IEnumerable<string[]> rows)
        {
            var saveDialog = new Microsoft.Win32.SaveFileDialog
            {
                FileName = $"{fileName}_{DateTime.Now:yyyyMMdd_HHmmss}",
                DefaultExt = ".csv",
                Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*"
            };

            if (saveDialog.ShowDialog() != true)
                return;

            try
            {
                var lines = rows.Select(row => string.Join(",", row.Select(cell => $"\"{CsvText.Escape(cell)}\"")));
                File.WriteAllLines(saveDialog.FileName, lines, Encoding.UTF8);

                MessageBox.Show(
                    $"Saved to:\n{saveDialog.FileName}",
                    "Export Successful",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to save the file:\n{ErrorLog.Write(ex)}",
                    "Save Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
