using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// Runs every time something is saved. It works out what changed, writes a line in the
    /// activity log and tells the people it affects. Doing it here means no page can forget to.
    /// </summary>
    public class ActivityRecorder
    {
        private readonly AppDbContext _db;
        private readonly User _who;
        private readonly string _name;

        // Notices about things being saved for the first time, and how to get the id later
        private readonly List<(Notice, Func<int>)> _aboutNewThings = new();

        private ActivityRecorder(AppDbContext db, User who)
        {
            _db = db;
            _who = who;
            _name = who.Employee?.FullName ?? who.Username;
        }

        /// <summary>Returns the notices that still need the id of what they're about.</summary>
        public static List<(Notice Notice, Func<int> Id)> Record(AppDbContext db, User? who)
        {
            // Nobody is signed in while the app sets up its own data
            if (who == null)
                return new();

            var recorder = new ActivityRecorder(db, who);
            var changes = db.ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
                .ToList();

            recorder.RecordPayslips(changes.Where(c => c.State == EntityState.Added).Select(c => c.Entity).OfType<Payslip>());

            // Approving leave also takes days off the balance. That is one action, not two
            bool isLeaveDecision = changes.Any(c => c.Entity is LeaveRequest && c.State == EntityState.Modified);

            foreach (var change in changes)
            {
                switch (change.Entity)
                {
                    case Employee employee when !isLeaveDecision: recorder.RecordEmployee(change, employee); break;
                    case User user: recorder.RecordUser(change, user); break;
                    case LeaveRequest leave: recorder.RecordLeave(change, leave); break;
                    case ExpenseClaim claim: recorder.RecordExpense(change, claim); break;
                    case Grievance grievance: recorder.RecordGrievance(change, grievance); break;
                    case Training training: recorder.RecordTraining(change, training); break;
                    case NewsPost post: recorder.RecordNews(change, post); break;
                    case Holiday holiday:
                        recorder.Log("Holidays", $"{Verb(change)} the holiday {holiday.Name} on {holiday.Date:d MMMM yyyy}");
                        break;
                    case Department department:
                        recorder.Log("Departments", $"{Verb(change)} the {department.Name} department");
                        break;
                }
            }

            return recorder._aboutNewThings;
        }

        // ========================================
        // WHAT EACH KIND OF CHANGE SAYS
        // ========================================

        // The names people see on the edit form
        private static readonly Dictionary<string, string> EmployeeFields = new()
        {
            [nameof(Employee.FirstName)] = "first name",
            [nameof(Employee.LastName)] = "last name",
            [nameof(Employee.Email)] = "email",
            [nameof(Employee.PhoneNumber)] = "phone number",
            [nameof(Employee.JobTitle)] = "job title",
            [nameof(Employee.DepartmentId)] = "department",
            [nameof(Employee.HireDate)] = "hire date",
            [nameof(Employee.Salary)] = "salary",
            [nameof(Employee.TaxRate)] = "tax rate",
            [nameof(Employee.AnnualLeaveBalance)] = "annual leave balance",
            [nameof(Employee.SickLeaveBalance)] = "sick leave balance"
        };

        private void RecordEmployee(EntityEntry change, Employee employee)
        {
            if (change.State == EntityState.Added)
            {
                Log("Employees", $"Added {employee.FullName} as {employee.JobTitle}");
                return;
            }

            if (Changed(change, nameof(Employee.IsActive)))
                Log("Employees", employee.IsActive
                    ? $"Turned {employee.FullName}'s account back on"
                    : $"Turned off {employee.FullName}'s account");

            // Only which details changed, never what they changed to. Salaries stay out of the log
            var fields = EmployeeFields.Where(f => Changed(change, f.Key)).Select(f => f.Value).ToList();
            if (fields.Count > 0)
                Log("Employees", $"Changed {employee.FullName}'s {InWords(fields)}");
        }

        private void RecordUser(EntityEntry change, User user)
        {
            if (change.State != EntityState.Modified)
                return;

            if (Changed(change, nameof(User.LastLoginDate)))
                Log("Sign-in", "Signed in");

            if (Changed(change, nameof(User.Password)))
            {
                Log("Employees", user.Id == _who.Id
                    ? "Changed their own password"
                    : $"Set a new password for {NameOf(user.EmployeeId)}");
                TellUser(user.Id, "An admin set a new password for you. You can change it to your own here", "Account");
            }
        }

        private void RecordLeave(EntityEntry change, LeaveRequest leave)
        {
            string type = leave.LeaveType.ToLower();
            string dates = Dates(leave.StartDate, leave.EndDate);

            if (change.State == EntityState.Added)
            {
                Log("Leave", $"Asked for {type}, {dates}");
                TellAdmins($"{_name} asked for {type}, {dates}", "Leave", () => leave.Id);
            }
            else if (change.State == EntityState.Deleted)
            {
                Log("Leave", $"Cancelled {Whose(leave.EmployeeId)} request for {type}, {dates}");
                ForgetNoticesAbout("Leave", leave.Id);
            }
            else if (Changed(change, nameof(LeaveRequest.Status)))
            {
                Log("Leave", $"{leave.Status} {Whose(leave.EmployeeId)} {type}, {dates}");
                MarkAnswered("Leave", leave.Id, leave.EmployeeId);
                Tell(leave.EmployeeId, $"Your {type} for {dates} was {leave.Status.ToLower()}", "Leave", () => leave.Id);
            }
        }

        private void RecordExpense(EntityEntry change, ExpenseClaim claim)
        {
            string what = $"{claim.Amount:C} {claim.Category.ToLower()} claim";

            if (change.State == EntityState.Added)
            {
                Log("Expenses", $"Made a {what}");
                TellAdmins($"{_name} made a {what}", "Expenses", () => claim.Id);
            }
            else if (change.State == EntityState.Deleted)
            {
                Log("Expenses", $"Cancelled {Whose(claim.EmployeeId)} {what}");
                ForgetNoticesAbout("Expenses", claim.Id);
            }
            else if (Changed(change, nameof(ExpenseClaim.Status)))
            {
                Log("Expenses", $"{claim.Status} {Whose(claim.EmployeeId)} {what}");
                MarkAnswered("Expenses", claim.Id, claim.EmployeeId);
                Tell(claim.EmployeeId, $"Your {what} was {claim.Status.ToLower()}", "Expenses", () => claim.Id);
            }
        }

        // What a grievance is about is private, so only the fact that there is one goes in the log
        private void RecordGrievance(EntityEntry change, Grievance grievance)
        {
            if (change.State == EntityState.Added)
            {
                Log("Grievances", "Submitted a grievance");
                TellAdmins($"{_name} submitted a grievance", "Grievances", () => grievance.Id);
            }
            else if (Changed(change, nameof(Grievance.Status)) && grievance.Status == "Closed")
            {
                Log("Grievances", $"Closed {Whose(grievance.EmployeeId)} grievance");
                MarkAnswered("Grievances", grievance.Id, grievance.EmployeeId);
                Tell(grievance.EmployeeId, $"Your grievance \"{grievance.Title}\" was closed", "Grievances", () => grievance.Id);
            }
            else if (Changed(change, nameof(Grievance.AdminResponse)))
            {
                Log("Grievances", $"Replied to {Whose(grievance.EmployeeId)} grievance");
                MarkAnswered("Grievances", grievance.Id, grievance.EmployeeId);
                Tell(grievance.EmployeeId, $"There is a reply to your grievance \"{grievance.Title}\"", "Grievances", () => grievance.Id);
            }
        }

        private void RecordTraining(EntityEntry change, Training training)
        {
            if (change.State == EntityState.Added)
            {
                Log("Training", $"Gave {NameOf(training.EmployeeId)} {training.TrainingType} to do");
                Tell(training.EmployeeId, $"You have new training to do: {training.TrainingType}", "Training", () => training.Id);
            }
            else if (Changed(change, nameof(Training.Status)) && training.Status == "Completed")
            {
                Log("Training", $"Signed off {Whose(training.EmployeeId)} {training.TrainingType}");
                Tell(training.EmployeeId, $"Your {training.TrainingType} was signed off", "Training", () => training.Id);
            }
        }

        private void RecordNews(EntityEntry change, NewsPost post)
        {
            Log("News", $"{Verb(change)} the news post \"{post.Title}\"");

            if (change.State == EntityState.Added)
            {
                foreach (int userId in _db.Users.Where(u => u.IsActive && u.Employee!.IsActive).Select(u => u.Id).ToList())
                    TellUser(userId, $"News: {post.Title}", "News", () => post.Id);
            }
            else if (change.State == EntityState.Deleted)
            {
                ForgetNoticesAbout("News", post.Id);
            }
        }

        // Catching up on payslips can make hundreds at once, so there is one line for each person
        private void RecordPayslips(IEnumerable<Payslip> payslips)
        {
            foreach (var person in payslips.GroupBy(p => p.EmployeeId))
            {
                string made = person.Count() == 1
                    ? $"a payslip for the week ending {person.First().PayPeriodEnd:d MMMM yyyy}"
                    : $"{person.Count()} payslips";

                Log("Payroll", person.Key == _who.EmployeeId
                    ? $"Got {made}"
                    : $"Made {NameOf(person.Key)} {made}");
                Tell(person.Key, $"You have {made}", "Pay");
            }
        }

        // ========================================
        // WRITING IT DOWN
        // ========================================

        private void Log(string area, string what) =>
            _db.ActivityLog.Add(new ActivityEntry { Who = _name, Area = area, What = what });

        private void Tell(int employeeId, string text, string page, Func<int>? aboutId = null)
        {
            foreach (int userId in _db.Users.Where(u => u.EmployeeId == employeeId).Select(u => u.Id).ToList())
                TellUser(userId, text, page, aboutId);
        }

        private void TellAdmins(string text, string page, Func<int> aboutId)
        {
            foreach (int userId in _db.Users.Where(u => u.Role == "Admin" && u.IsActive).Select(u => u.Id).ToList())
                TellUser(userId, text, page, aboutId);
        }

        private void TellUser(int userId, string text, string page, Func<int>? aboutId = null)
        {
            // Nobody needs telling about something they just did themselves
            if (userId == _who.Id || !NoticeBoard.SettingsFor(_db, userId).Wants(page))
                return;

            var notice = new Notice { UserId = userId, Text = text, Page = page };
            _db.Notices.Add(notice);
            if (aboutId != null)
                _aboutNewThings.Add((notice, aboutId));
        }

        // Once one admin answers a request, the others don't need to look at it
        private void MarkAnswered(string page, int id, int askedBy)
        {
            foreach (var notice in _db.Notices.Where(n => n.Page == page && n.AboutId == id && !n.IsRead && n.User!.EmployeeId != askedBy))
                notice.IsRead = true;
        }

        // The request is gone, so a notice about it would open nothing
        private void ForgetNoticesAbout(string page, int id) =>
            _db.Notices.RemoveRange(_db.Notices.Where(n => n.Page == page && n.AboutId == id));

        // ========================================
        // WORDING
        // ========================================

        private static bool Changed(EntityEntry change, string property) =>
            change.State == EntityState.Modified &&
            !Equals(change.Property(property).OriginalValue, change.Property(property).CurrentValue);

        private static string Verb(EntityEntry change) => change.State switch
        {
            EntityState.Added => "Added",
            EntityState.Deleted => "Deleted",
            _ => "Changed"
        };

        private string NameOf(int employeeId) =>
            _db.Employees.Where(e => e.Id == employeeId).AsNoTracking().FirstOrDefault()?.FullName ?? "someone";

        private string Whose(int employeeId) =>
            employeeId == _who.EmployeeId ? "their own" : $"{NameOf(employeeId)}'s";

        private static string Dates(DateTime start, DateTime end) =>
            start.Date == end.Date ? $"{start:d MMM}" : $"{start:d MMM} to {end:d MMM}";

        private static string InWords(List<string> items) =>
            items.Count == 1 ? items[0] : $"{string.Join(", ", items.SkipLast(1))} and {items[^1]}";
    }
}
