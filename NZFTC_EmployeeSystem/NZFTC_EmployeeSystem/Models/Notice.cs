using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>A message for one person, shown in the notification panel.</summary>
    public class Notice
    {
        public const string Reminder = "Reminders";

        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }

        public string Text { get; set; } = string.Empty;
        public string Page { get; set; } = string.Empty; // The page that opens when it's clicked
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsRead { get; set; }

        // These came later. They can be empty, so NewTables can add them to an older employee.db
        public int? AboutId { get; set; }           // The request, claim or training it's about
        public string? Kind { get; set; }           // "Reminders", or empty for everything else
        public DateTime? RemovedDate { get; set; }  // Kept for a while so it can be put back

        /// <summary>What someone picks when they choose what to hear about.</summary>
        [NotMapped]
        public string Topic => Kind ?? Page;
    }
}
