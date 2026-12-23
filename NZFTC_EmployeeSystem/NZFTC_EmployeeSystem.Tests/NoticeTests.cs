using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

// The notification panel: what it lists, what fills it and what people can turn off
[Collection("Signed in")]
public class NoticeTests : IDisposable
{
    private const int Admin = 1;
    private const int Trainer = 12;

    // A Monday with no holidays near it
    private static readonly DateTime Today = new(2026, 8, 10);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly AppDbContext _db;

    public NoticeTests()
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

    private User Person(int id) => _db.Users.Include(u => u.Employee).Single(u => u.Id == id);

    private Notice Give(int userId, string text, DateTime? when = null, bool isRead = false)
    {
        var notice = new Notice { UserId = userId, Text = text, Page = "News", IsRead = isRead, CreatedDate = when ?? DateTime.Now };
        _db.Notices.Add(notice);
        _db.SaveChanges();
        return notice;
    }

    private LeaveRequest AskForLeave(int employeeId, DateTime start, DateTime asked, string status = "Pending")
    {
        var leave = new LeaveRequest
        {
            EmployeeId = employeeId, LeaveType = "Annual Leave", Status = status, RequestDate = asked, Reason = "",
            StartDate = start, EndDate = start, DaysRequested = 1
        };
        _db.LeaveRequests.Add(leave);
        _db.SaveChanges();
        return leave;
    }

    private List<string> RemindersFor(int userId, DateTime today)
    {
        Reminders.Run(_db, Person(userId), today);
        return _db.Notices.Where(n => n.UserId == userId && n.Kind == Notice.Reminder).OrderBy(n => n.Id).Select(n => n.Text).ToList();
    }

    [Fact]
    public void NoticesFromTheFirstVersionGetTheNewColumns()
    {
        _db.Database.ExecuteSqlRaw("""
            DROP TABLE "Notices";
            CREATE TABLE "Notices" ("Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT, "UserId" INTEGER NOT NULL,
                "Text" TEXT NOT NULL, "Page" TEXT NOT NULL, "CreatedDate" TEXT NOT NULL, "IsRead" INTEGER NOT NULL);
            INSERT INTO "Notices" ("UserId", "Text", "Page", "CreatedDate", "IsRead") VALUES (1, 'From before', 'News', '2026-12-01 09:00:00', 0);
            """);

        using var updated = Open();
        NewTables.AddMissing(updated);
        NewTables.AddMissing(updated);

        var notice = Assert.Single(new NoticeBoard(updated, Admin).Latest(10, unreadOnly: true));
        Assert.Equal("From before", notice.Text);
        Assert.Null(notice.AboutId);
        Assert.Equal("News", notice.Topic);
    }

    [Fact]
    public void ListIsNewestFirstAndOnlyYourOwn()
    {
        Give(Admin, "Old", Today);
        Give(Admin, "New", Today.AddDays(1), isRead: true);
        Give(Trainer, "Someone else's", Today);

        var board = new NoticeBoard(_db, Admin);
        Assert.Equal(["New", "Old"], board.Latest(10, unreadOnly: false).Select(n => n.Text));
        Assert.Equal(["Old"], board.Latest(10, unreadOnly: true).Select(n => n.Text));
        Assert.Equal(["New"], board.Latest(1, unreadOnly: false).Select(n => n.Text));
        Assert.Equal(1, board.CountUnread());
    }

    [Fact]
    public void NobodyCanChangeSomeoneElses()
    {
        var notice = Give(Trainer, "Private");
        var board = new NoticeBoard(_db, Admin);

        board.SetRead(notice.Id, true);
        Assert.Empty(board.Remove(notice.Id));
        board.MarkAllRead();

        Assert.Equal(1, new NoticeBoard(_db, Trainer).CountUnread());
    }

    [Fact]
    public void RemovedOnesCanBePutBack()
    {
        var read = Give(Admin, "Read", isRead: true);
        Give(Admin, "Unread");
        var board = new NoticeBoard(_db, Admin);

        var removed = board.RemoveRead();
        Assert.Equal([read.Id], removed);
        Assert.Equal(["Unread"], board.Latest(10, unreadOnly: false).Select(n => n.Text));

        board.PutBack(removed);
        Assert.Equal(2, board.Latest(10, unreadOnly: false).Count);
    }

    [Fact]
    public void OldOnesAreForgottenUnlessUnread()
    {
        var longAgo = Today.AddDays(-NoticeBoard.KeepForDays - 1);
        Give(Admin, "Old and read", longAgo, isRead: true);
        Give(Admin, "Old and unread", longAgo);
        Give(Admin, "Recent", Today, isRead: true);

        new NoticeBoard(_db, Admin).ForgetOld(Today);
        Assert.Equal(["Old and unread", "Recent"], _db.Notices.OrderBy(n => n.Id).Select(n => n.Text));
    }

    [Fact]
    public void NewOnesAreFoundAfterTheLastOneSeen()
    {
        Give(Admin, "Seen");
        var board = new NoticeBoard(_db, Admin);
        int last = board.NewestId();
        Assert.Empty(board.UnreadSince(last));

        Give(Admin, "New");
        Assert.Equal("New", Assert.Single(board.UnreadSince(last)).Text);
    }

    [Theory]
    [InlineData(0, "Today")]
    [InlineData(1, "Yesterday")]
    [InlineData(2, "Last 7 days")]
    [InlineData(6, "Last 7 days")]
    [InlineData(7, "Older")]
    public void HeadingsGoByTheDay(int daysAgo, string heading) =>
        Assert.Equal(heading, NoticeBoard.DayHeading(Today.AddDays(-daysAgo).AddHours(23), Today.AddHours(8)));

    [Fact]
    public void NoticesKnowWhichRequestTheyAreAbout()
    {
        Session.Current = Person(Trainer);
        var leave = AskForLeave(Trainer, Today.AddDays(30), Today);
        Assert.Equal(leave.Id, _db.Notices.Single(n => n.UserId == Admin).AboutId);

        // Answering it means no admin still needs to look
        Session.Current = Person(Admin);
        leave.Status = "Approved";
        _db.SaveChanges();
        Assert.True(_db.Notices.Single(n => n.UserId == Admin).IsRead);

        var answer = _db.Notices.Single(n => n.UserId == Trainer);
        Assert.Equal(leave.Id, answer.AboutId);
        Assert.False(answer.IsRead);
    }

    [Fact]
    public void CancellingARequestTakesItsNoticeAway()
    {
        Session.Current = Person(Trainer);
        var leave = AskForLeave(Trainer, Today.AddDays(30), Today);
        Assert.Single(_db.Notices);

        _db.LeaveRequests.Remove(leave);
        _db.SaveChanges();
        Assert.Empty(_db.Notices);
    }

    [Fact]
    public void TurnedOffTopicsSendNothing()
    {
        var board = new NoticeBoard(_db, Trainer);
        var settings = board.Settings();
        settings.Set("News", false);
        board.Save(settings);

        Session.Current = Person(Admin);
        _db.NewsPosts.Add(new NewsPost { Title = "Quiet", Body = "Nobody hears this" });
        _db.SaveChanges();
        Assert.Empty(_db.Notices);

        settings.Set("News", true);
        board.Save(settings);
        _db.NewsPosts.Add(new NewsPost { Title = "Loud", Body = "The trainer hears this" });
        _db.SaveChanges();
        Assert.Equal(Trainer, Assert.Single(_db.Notices).UserId);
        Assert.Single(_db.NoticeSettings);
    }

    [Fact]
    public void ANewPasswordFromAnAdminIsMentioned()
    {
        Session.Current = Person(Admin);
        Person(Trainer).Password = "changed";
        _db.SaveChanges();
        Assert.Equal("Account", Assert.Single(_db.Notices).Page);

        Session.Current = Person(Trainer);
        Person(Trainer).Password = "changed again";
        _db.SaveChanges();
        Assert.Single(_db.Notices);
        Assert.Equal("Changed their own password", _db.ActivityLog.OrderBy(a => a.Id).Last().What);
    }

    [Fact]
    public void LeaveComingUpIsRemindedOnce()
    {
        AskForLeave(Trainer, Today.AddDays(2), Today.AddDays(-20), "Approved");
        AskForLeave(Trainer, Today.AddDays(9), Today.AddDays(-20), "Approved");

        Assert.Equal("Your annual leave starts on Wednesday 12 August", Assert.Single(RemindersFor(Trainer, Today)));

        // Not even after it has been removed
        new NoticeBoard(_db, Trainer).Remove(_db.Notices.Single().Id);
        Assert.Single(RemindersFor(Trainer, Today.AddDays(1)));
    }

    [Fact]
    public void AdminsAreRemindedAboutRequestsLeftWaiting()
    {
        var asked = Today.AddHours(-10);
        AskForLeave(Trainer, Today.AddDays(40), asked);
        Assert.Empty(RemindersFor(Admin, Today));
        Assert.Empty(RemindersFor(Admin, Today.AddDays(1)));
        Assert.Equal("Sarah Wilson is still waiting to hear about annual leave from 19 September", Assert.Single(RemindersFor(Admin, Today.AddDays(2))));

        // The person who asked doesn't get that one
        Assert.Empty(RemindersFor(Trainer, Today.AddDays(2)));
    }

    [Fact]
    public void HolidaysComingUpAreMentioned()
    {
        HolidayTopUp.Run(_db, new DateTime(2026, 12, 23));
        Assert.Contains("Christmas Day is on Friday 25 December", RemindersFor(Admin, new DateTime(2026, 12, 23)));
    }

    [Fact]
    public void RemindersCanBeTurnedOff()
    {
        var board = new NoticeBoard(_db, Trainer);
        var settings = board.Settings();
        settings.Set(Notice.Reminder, false);
        board.Save(settings);

        AskForLeave(Trainer, Today.AddDays(2), Today.AddDays(-20), "Approved");
        Assert.Empty(RemindersFor(Trainer, Today));
    }
}
