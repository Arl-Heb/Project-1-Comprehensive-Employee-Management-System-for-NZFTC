using System;
using System.Collections.Generic;
using System.Linq;

namespace NZFTC_EmployeeSystem.Models
{
    /// <summary>What one person wants to hear about. Nobody has a row until they change something.</summary>
    public class NoticeSettings
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User? User { get; set; }

        public string TurnedOff { get; set; } = string.Empty; // Topics with commas between them
        public bool ShowPopUps { get; set; } = true;

        public bool Wants(string topic) => !Topics().Contains(topic);

        public void Set(string topic, bool wanted)
        {
            var topics = Topics();
            topics.Remove(topic);
            if (!wanted)
                topics.Add(topic);
            TurnedOff = string.Join(",", topics);
        }

        private List<string> Topics() =>
            TurnedOff.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    }
}
