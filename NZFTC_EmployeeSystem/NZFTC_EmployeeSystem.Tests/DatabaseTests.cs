using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

// Each test gets a database of its own that only lives in memory. Who is signed in is shared
// by the whole app, so the classes that sign someone in take turns.
[Collection("Signed in")]
public class DatabaseTests : IDisposable
{
    private static readonly string[] AddedTables = ["NewsPosts", "ExpenseClaims", "ActivityLog", "Notices", "NoticeSettings"];

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;

    public DatabaseTests()
    {
        _connection.Open();
        _db = Open();
        _db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Session.Current = null;
        _db.Dispose();
        _connection.Dispose();
    }

    private AppDbContext Open() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);

    private void SignIn(string username) =>
        Session.Current = _db.Users.Include(u => u.Employee).Single(u => u.Username == username);

    private string LastLogged() => _db.ActivityLog.OrderBy(a => a.Id).Last().What;

    [Fact]
    public void OldDatabaseGetsTheNewTablesAndKeepsItsData()
    {
        foreach (var table in AddedTables)
#pragma warning disable EF1002 // the names come from the list above
            _db.Database.ExecuteSqlRaw($"DROP TABLE \"{table}\"");
#pragma warning restore EF1002
        _db.Employees.Find(1)!.JobTitle = "Changed before the update";
        _db.SaveChanges();

        using var updated = Open();
        NewTables.AddMissing(updated);

        Assert.Equal("Changed before the update", updated.Employees.Single(e => e.Id == 1).JobTitle);
        Assert.Equal(3, updated.NewsPosts.Count());
        Assert.Empty(updated.ExpenseClaims);
        Assert.Empty(updated.ActivityLog);
        Assert.Empty(updated.Notices);

        // Running it again changes nothing
        NewTables.AddMissing(updated);
        Assert.Equal(3, updated.NewsPosts.Count());
    }

    [Fact]
    public void NothingIsLoggedWhenNobodyIsSignedIn()
    {
        _db.Departments.Add(new Department { Name = "Legal" });
        _db.SaveChanges();
        Assert.Empty(_db.ActivityLog);
    }

    [Fact]
    public void AskingForLeaveTellsTheAdminAndApprovingTellsThePerson()
    {
        SignIn("trainer");
        var leave = new LeaveRequest
        {
            EmployeeId = 12, LeaveType = "Annual Leave", Status = "Pending", RequestDate = DateTime.Now, Reason = "",
            StartDate = new(2027, 3, 1), EndDate = new(2027, 3, 3), DaysRequested = 3
        };
        _db.LeaveRequests.Add(leave);
        _db.SaveChanges();

        var forAdmin = Assert.Single(_db.Notices);
        Assert.Equal(1, forAdmin.UserId);
        Assert.StartsWith("Sarah Wilson asked for annual leave", forAdmin.Text);

        SignIn("admin");
        leave.Status = "Approved";
        _db.Employees.Find(12)!.AnnualLeaveBalance -= 3;
        _db.SaveChanges();

        Assert.StartsWith("Approved Sarah Wilson's annual leave", LastLogged());
        Assert.Equal(2, _db.ActivityLog.Count());
        Assert.Contains("was approved", _db.Notices.Single(n => n.UserId == 12).Text);
    }

    [Fact]
    public void SalariesStayOutOfTheLog()
    {
        SignIn("admin");
        _db.Employees.Find(12)!.Salary = 81234;
        _db.SaveChanges();
        Assert.Equal("Changed Sarah Wilson's salary", LastLogged());
    }

    [Fact]
    public void ManyPayslipsMakeOneLine()
    {
        SignIn("admin");
        for (int week = 0; week < 5; week++)
        {
            _db.Payslips.Add(new Payslip
            {
                EmployeeId = 12, GeneratedByUserId = 1,
                PayPeriodStart = new DateTime(2026, 6, 1).AddDays(7 * week),
                PayPeriodEnd = new DateTime(2026, 6, 7).AddDays(7 * week)
            });
        }
        _db.SaveChanges();

        Assert.Equal("Made Sarah Wilson 5 payslips", Assert.Single(_db.ActivityLog).What);
        Assert.Equal("You have 5 payslips", Assert.Single(_db.Notices).Text);
    }

    [Fact]
    public void NewsGoesToEveryoneButTheWriter()
    {
        SignIn("admin");
        _db.NewsPosts.Add(new NewsPost { Title = "Office closed Friday", Body = "Back on Monday" });
        _db.SaveChanges();
        Assert.Equal(12, Assert.Single(_db.Notices).UserId);
    }
}
