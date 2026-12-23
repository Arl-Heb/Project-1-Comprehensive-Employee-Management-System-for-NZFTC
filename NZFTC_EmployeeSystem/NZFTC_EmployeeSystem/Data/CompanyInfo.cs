using System.IO;
using System.Text.Json;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// What the Contact / About Us page shows. Admins can edit it, and it is kept in
    /// company-info.json beside the database so the changes are still there next time.
    /// </summary>
    public class CompanyInfo
    {
        public string AnnouncementTitle { get; set; } = "SERVICE DOWNTIME ANNOUNCEMENT";
        public string Announcement { get; set; } = "This is only just a course project";
        public string SupportEmail { get; set; } = "support@NZFTC.com";
        public string AdminEmail { get; set; } = "admin@NZFTC.com";
        public string SupportNumber { get; set; } = "0800-123-666";
        public string CompanyName { get; set; } = "New Zealand Finance and Trade Company (NZFTC)";
        public string Address { get; set; } = "Level 4, 3 City Road Auckland 1010";
        public string Business { get; set; } = "Financial and Trade Services";
        public string Email { get; set; } = "NZFTC_Company@NZFTC.com";
        public string ContactNumber { get; set; } = "0800-123-1234";

        public static CompanyInfo Load(string path)
        {
            // Nothing has been edited yet
            if (!File.Exists(path)) return new CompanyInfo();

            return JsonSerializer.Deserialize<CompanyInfo>(File.ReadAllText(path)) ?? new CompanyInfo();
        }

        public void Save(string path)
        {
            // Write a copy first, so the old file survives if this gets cut off half way
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporary, path, overwrite: true);
        }
    }
}
