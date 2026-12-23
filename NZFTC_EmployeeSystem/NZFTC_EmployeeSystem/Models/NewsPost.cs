using System;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>One item of company news. Admins write them and everyone can read them.</summary>
    public class NewsPost
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;

        // Pinned posts stay at the top of the list
        public bool IsPinned { get; set; }

        public DateTime PostedDate { get; set; } = DateTime.Now;

        // Empty for the posts that come with the app
        public int? PostedByUserId { get; set; }
        public User? PostedByUser { get; set; }
    }
}
