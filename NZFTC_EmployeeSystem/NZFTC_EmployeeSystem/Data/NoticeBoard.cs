using System;
using System.Collections.Generic;
using System.Linq;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// One person's notifications. Everything here only touches notices that belong to them.
    /// </summary>
    public class NoticeBoard
    {
        public const int KeepForDays = 90;

        private readonly AppDbContext _db;
        private readonly int _userId;

        public NoticeBoard(AppDbContext db, int userId)
        {
            _db = db;
            _userId = userId;
        }

        private IQueryable<Notice> Mine => _db.Notices.Where(n => n.UserId == _userId && n.RemovedDate == null);

        public int CountUnread() => Mine.Count(n => !n.IsRead);

        public List<Notice> Latest(int howMany, bool unreadOnly) =>
            Mine.Where(n => !unreadOnly || !n.IsRead)
                .OrderByDescending(n => n.CreatedDate).ThenByDescending(n => n.Id)
                .Take(howMany)
                .ToList();

        public int NewestId() => _db.Notices.Where(n => n.UserId == _userId).Max(n => (int?)n.Id) ?? 0;

        /// <summary>Unread ones that turned up after the given one, newest first.</summary>
        public List<Notice> UnreadSince(int id) =>
            Mine.Where(n => !n.IsRead && n.Id > id).OrderByDescending(n => n.Id).ToList();

        public void SetRead(int id, bool isRead)
        {
            foreach (var notice in Mine.Where(n => n.Id == id))
                notice.IsRead = isRead;
            _db.SaveChanges();
        }

        public void MarkAllRead()
        {
            foreach (var notice in Mine.Where(n => !n.IsRead))
                notice.IsRead = true;
            _db.SaveChanges();
        }

        /// <summary>Takes one off the list. Returns what was removed, for PutBack.</summary>
        public List<int> Remove(int id) => Remove(Mine.Where(n => n.Id == id));

        /// <summary>Takes everything already read off the list.</summary>
        public List<int> RemoveRead() => Remove(Mine.Where(n => n.IsRead));

        private List<int> Remove(IQueryable<Notice> which)
        {
            var notices = which.ToList();
            foreach (var notice in notices)
                notice.RemovedDate = DateTime.Now;
            _db.SaveChanges();
            return notices.Select(n => n.Id).ToList();
        }

        public void PutBack(List<int> ids)
        {
            foreach (var notice in _db.Notices.Where(n => n.UserId == _userId && ids.Contains(n.Id)))
                notice.RemovedDate = null;
            _db.SaveChanges();
        }

        /// <summary>Clears out old ones for good. Anything still unread stays.</summary>
        public void ForgetOld(DateTime today)
        {
            var oldest = today.AddDays(-KeepForDays);
            _db.Notices.RemoveRange(_db.Notices.Where(n =>
                n.UserId == _userId && n.CreatedDate < oldest && (n.IsRead || n.RemovedDate != null)));
            _db.SaveChanges();
        }

        public NoticeSettings Settings() => SettingsFor(_db, _userId);

        public static NoticeSettings SettingsFor(AppDbContext db, int userId) =>
            db.NoticeSettings.FirstOrDefault(s => s.UserId == userId) ?? new NoticeSettings { UserId = userId };

        public void Save(NoticeSettings settings)
        {
            if (settings.Id == 0)
                _db.NoticeSettings.Add(settings);
            _db.SaveChanges();
        }

        /// <summary>The heading a notice goes under.</summary>
        public static string DayHeading(DateTime when, DateTime today)
        {
            if (when.Date >= today.Date) return "Today";
            if (when.Date == today.Date.AddDays(-1)) return "Yesterday";
            if (when.Date > today.Date.AddDays(-7)) return "Last 7 days";
            return "Older";
        }
    }
}
