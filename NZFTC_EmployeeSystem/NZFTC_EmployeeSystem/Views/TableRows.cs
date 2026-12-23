using System;
using System.Linq;
using System.Windows.Controls;

namespace NZFTC_EmployeeSystem.Views
{
    public static class TableRows
    {
        /// <summary>
        /// Selects the row that fits and scrolls to it. Returns false when the table doesn't have it.
        /// </summary>
        public static bool Pick<T>(DataGrid table, Func<T, bool> fits) where T : class
        {
            var row = table.Items.OfType<T>().FirstOrDefault(fits);
            if (row == null)
                return false;

            table.SelectedItem = row;

            // A table on a tab that hasn't been opened yet can't scroll until it's on screen
            if (table.IsLoaded)
                table.ScrollIntoView(row);
            else
                table.Loaded += (_, _) => table.ScrollIntoView(row);
            return true;
        }
    }
}
