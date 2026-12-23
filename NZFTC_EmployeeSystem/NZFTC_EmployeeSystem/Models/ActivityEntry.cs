using System;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>
    /// One line of the activity log. The name is saved as text, so the line
    /// still makes sense after the person or the record is gone.
    /// </summary>
    public class ActivityEntry
    {
        public int Id { get; set; }
        public DateTime When { get; set; } = DateTime.Now;
        public string Who { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty; // Leave, Payroll, Employees...
        public string What { get; set; } = string.Empty;
    }
}
