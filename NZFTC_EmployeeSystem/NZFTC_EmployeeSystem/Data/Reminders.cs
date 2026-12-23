using System;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// Notices about things nobody just did: leave that starts soon, training left undone and
    /// requests that have waited too long. It runs at sign-in, and each one is only sent once.
    /// </summary>
    public class Reminders
    {
        public const int DaysAhead = 3;
        public const int RequestDays = 3;
        public const int GrievanceDays = 7;
        public const int TrainingDays = 7;

        private readonly AppDbContext _db;
        private readonly User _user;
        private readonly DateTime _today;

        private Reminders(AppDbContext db, User user, DateTime today)
        {
            _db = db;
            _user = user;
            _today = today.Date;
        }

        public static void Run(AppDbContext db, User user, DateTime today)
        {
            if (!NoticeBoard.SettingsFor(db, user.Id).Wants(Notice.Reminder))
                return;

            var reminders = new Reminders(db, user, today);
            reminders.AboutHolidays();
            reminders.AboutOwnLeave();
            reminders.AboutOwnTraining();
            if (user.Role == "Admin")
                reminders.AboutWaitingRequests();
            db.SaveChanges();
        }

        private void AboutHolidays()
        {
            var last = _today.AddDays(DaysAhead);
            foreach (var holiday in _db.Holidays.Where(h => h.Date > _today && h.Date <= last).OrderBy(h => h.Date).ToList())
                Remind($"{holiday.Name} is on {holiday.Date:dddd d MMMM}", "Holidays", holiday.Id);
        }

        private void AboutOwnLeave()
        {
            var last = _today.AddDays(DaysAhead);
            var soon = _db.LeaveRequests
                .Where(l => l.EmployeeId == _user.EmployeeId && l.Status == "Approved" && l.StartDate > _today && l.StartDate <= last)
                .ToList();

            foreach (var leave in soon)
                Remind($"Your {leave.LeaveType.ToLower()} starts on {leave.StartDate:dddd d MMMM}", "Leave", leave.Id);
        }

        // Training has no date on it, so the first message about it is what the days are counted from
        private void AboutOwnTraining()
        {
            // Only staff have a page that shows their own training
            if (_user.Role != "Employee")
                return;

            var toldRecently = _db.Notices
                .Where(n => n.UserId == _user.Id && n.Page == "Training" && n.CreatedDate > _today.AddDays(-TrainingDays))
                .Select(n => n.AboutId)
                .ToHashSet();

            foreach (var training in _db.Trainings.Where(t => t.EmployeeId == _user.EmployeeId && t.Status != "Completed").ToList())
            {
                if (!toldRecently.Contains(training.Id))
                    Remind($"You still have {training.TrainingType} to finish", "Training", training.Id);
            }
        }

        private void AboutWaitingRequests()
        {
            var asked = _today.AddDays(1 - RequestDays);
            var soon = _today.AddDays(DaysAhead);

            foreach (var leave in _db.LeaveRequests.Include(l => l.Employee)
                .Where(l => l.Status == "Pending" && l.EmployeeId != _user.EmployeeId && l.RequestDate < _today && (l.RequestDate < asked || l.StartDate <= soon)).ToList())
                Remind($"{leave.Employee.FullName} is still waiting to hear about {leave.LeaveType.ToLower()} from {leave.StartDate:d MMMM}", "Leave", leave.Id);

            foreach (var claim in _db.ExpenseClaims.Include(c => c.Employee)
                .Where(c => c.Status == "Pending" && c.EmployeeId != _user.EmployeeId && c.RequestDate < asked).ToList())
                Remind($"{claim.Employee.FullName} is still waiting to hear about a {claim.Amount:C} claim", "Expenses", claim.Id);

            var submitted = _today.AddDays(1 - GrievanceDays);
            foreach (var grievance in _db.Grievances.Include(g => g.Employee)
                .Where(g => g.Status == "Open" && g.EmployeeId != _user.EmployeeId && g.RequestDate < submitted).ToList())
                Remind($"{grievance.Employee.FullName}'s grievance hasn't been answered yet", "Grievances", grievance.Id);
        }

        // Ones that were read or removed still count, so a reminder never comes back
        private void Remind(string text, string page, int aboutId)
        {
            bool alreadySent = _db.Notices.Any(n =>
                n.UserId == _user.Id && n.Kind == Notice.Reminder && n.Page == page && n.AboutId == aboutId && n.Text == text);

            if (!alreadySent)
                _db.Notices.Add(new Notice { UserId = _user.Id, Text = text, Page = page, AboutId = aboutId, Kind = Notice.Reminder });
        }
    }
}
