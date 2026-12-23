using Microsoft.EntityFrameworkCore;
using NZFTC_EmployeeSystem.Data;
using NZFTC_EmployeeSystem.Models;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class BackupsTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 23, 9, 30, 0);

    private readonly string _folder = Directory.CreateTempSubdirectory("nzftc-backups").FullName;
    private readonly string _database;
    private readonly Backups _backups;

    public BackupsTests()
    {
        _database = Path.Combine(_folder, "employee.db");
        _backups = new Backups(_database);
        using var db = Open();
        db.Database.EnsureCreated();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private AppDbContext Open() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlite($"Data Source={_database};Pooling=False").Options);

    private void AddDepartment(string name)
    {
        using var db = Open();
        db.Departments.Add(new Department { Name = name });
        db.SaveChanges();
    }

    private bool HasDepartment(string name)
    {
        using var db = Open();
        return db.Departments.Any(d => d.Name == name);
    }

    [Fact]
    public void OnlyOneIsMadeEachDay()
    {
        _backups.MakeDaily(Now);
        _backups.MakeDaily(Now.AddHours(3));
        Assert.Equal("Daily", Assert.Single(_backups.All()).Kind);

        _backups.MakeDaily(Now.AddDays(1));
        Assert.Equal(2, _backups.All().Count);
    }

    [Fact]
    public void GoingBackUndoesWhatCameAfterAndCanBeUndoneToo()
    {
        AddDepartment("Before");
        _backups.MakeByHand(Now);
        AddDepartment("After");

        _backups.GoBackTo(_backups.All().Single(), Now.AddMinutes(1));
        Assert.True(HasDepartment("Before"));
        Assert.False(HasDepartment("After"));

        // Reading one leaves nothing else behind in the folder
        Assert.All(Directory.GetFiles(Path.Combine(_folder, "Backups")), file => Assert.EndsWith(".db", file));

        var safetyCopy = _backups.All().Single(b => b.Kind == "Before going back");
        _backups.GoBackTo(safetyCopy, Now.AddMinutes(2));
        Assert.True(HasDepartment("After"));
    }

    [Fact]
    public void OldDailyOnesAreDeletedButNotTheOthers()
    {
        _backups.MakeByHand(Now.AddDays(-100));
        for (int day = 0; day < Backups.KeepDaily + 3; day++)
            _backups.MakeDaily(Now.AddDays(day));

        var daily = _backups.All().Where(b => b.Kind == "Daily").ToList();
        Assert.Equal(Backups.KeepDaily, daily.Count);
        Assert.Equal(Now.AddDays(Backups.KeepDaily + 2).Date, daily[0].Made);
        Assert.Single(_backups.All(), b => b.Kind == "By hand");
    }

    [Fact]
    public void ABadFileIsNeverPutBack()
    {
        _backups.MakeByHand(Now);
        var backup = _backups.All().Single();
        File.WriteAllText(backup.Path, "This is not a database, it is only a text file with the wrong name.");

        Assert.Throws<InvalidDataException>(() => _backups.GoBackTo(backup, Now));
        Assert.True(HasDepartment("IT"));
        Assert.NotNull(Backups.Problem(Path.Combine(_folder, "missing.db")));
    }
}
