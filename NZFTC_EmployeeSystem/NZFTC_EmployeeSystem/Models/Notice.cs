using System;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>A message for one person, shown under the bell at the top of the window.</summary>
    public class Notice
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }

        public string Text { get; set; } = string.Empty;
        public string Page { get; set; } = string.Empty; // The page that opens when it's clicked
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsRead { get; set; }
    }
}
