using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// Copies of the database, kept in a Backups folder beside it. One is made each day the
    /// app is used, and SQLite does the copying so a copy is never half way through a save.
    /// </summary>
    public class Backups
    {
        public const int KeepDaily = 14;
        public const int KeepOthers = 10;

        private const string Daily = "Daily";
        private const string ByHand = "By hand";
        private const string BeforeRestore = "Before going back";

        // The kind goes in the file name, so the folder makes sense on its own
        private static readonly (string Kind, string Start)[] Kinds =
        {
            (Daily, "daily-"), (ByHand, "by-hand-"), (BeforeRestore, "before-going-back-")
        };

        private const string DayFormat = "yyyy-MM-dd";
        private const string TimeFormat = "yyyy-MM-dd-HHmmss";
        private static readonly string[] DateFormats = { DayFormat, TimeFormat };

        private readonly string _database;
        private readonly string _folder;

        public Backups(string database)
        {
            _database = database;
            _folder = Path.Combine(Path.GetDirectoryName(database)!, "Backups");
        }

        public record Backup(string Path, string Kind, DateTime Made, long Bytes)
        {
            public string Size => Bytes < 1024 * 1024 ? $"{Math.Max(1, Bytes / 1024)} KB" : $"{Bytes / 1024.0 / 1024.0:0.0} MB";
        }

        /// <summary>All of them, newest first.</summary>
        public List<Backup> All()
        {
            if (!Directory.Exists(_folder))
                return new List<Backup>();

            return new DirectoryInfo(_folder).GetFiles("*.db")
                .Select(Read)
                .OfType<Backup>()
                .OrderByDescending(b => b.Made)
                .ToList();
        }

        // The date comes from the name too. The file's own date changes when it's copied around
        private static Backup? Read(FileInfo file)
        {
            foreach (var (kind, start) in Kinds)
            {
                if (file.Name.StartsWith(start) &&
                    DateTime.TryParseExact(Path.GetFileNameWithoutExtension(file.Name)[start.Length..], DateFormats,
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var made))
                    return new Backup(file.FullName, kind, made, file.Length);
            }
            return null;
        }

        public void MakeDaily(DateTime now)
        {
            string path = Path.Combine(_folder, $"daily-{now.ToString(DayFormat)}.db");
            if (File.Exists(_database) && !File.Exists(path))
                CopyTo(path);
        }

        public void MakeByHand(DateTime now) =>
            CopyTo(Path.Combine(_folder, $"by-hand-{now.ToString(TimeFormat)}.db"));

        /// <summary>
        /// Puts the whole database back to how it was. What is there now gets copied first,
        /// so this can be undone too.
        /// </summary>
        public void GoBackTo(Backup backup, DateTime now)
        {
            if (Problem(backup.Path) is string problem)
                throw new InvalidDataException(problem);

            CopyTo(Path.Combine(_folder, $"before-going-back-{now.ToString(TimeFormat)}.db"));
            Copy(backup.Path, _database, journal: "WAL");
        }

        /// <summary>Says why a backup can't be used, or null when it can.</summary>
        public static string? Problem(string path)
        {
            if (!File.Exists(path))
                return "That backup isn't in the Backups folder any more.";

            try
            {
                using var file = Open(path, SqliteOpenMode.ReadOnly);
                using var command = file.CreateCommand();

                command.CommandText = "PRAGMA integrity_check";
                if (command.ExecuteScalar() as string != "ok")
                    return "That backup is damaged.";

                command.CommandText = "SELECT COUNT(*) FROM Users WHERE Role = 'Admin' AND IsActive = 1";
                return Convert.ToInt32(command.ExecuteScalar()) > 0 ? null : "Nobody could sign in as an admin with that backup.";
            }
            catch (SqliteException)
            {
                return "That file isn't a backup of this system.";
            }
        }

        private void CopyTo(string path)
        {
            Directory.CreateDirectory(_folder);

            // Finish the copy under another name first. If it gets cut off, it won't pass for a real one
            string unfinished = path + ".part";
            File.Delete(unfinished);
            Copy(_database, unfinished, journal: "DELETE");
            File.Move(unfinished, path, overwrite: true);

            DeleteOldOnes();
        }

        private void DeleteOldOnes()
        {
            var all = All();
            foreach (var old in all.Where(b => b.Kind == Daily).Skip(KeepDaily)
                .Concat(all.Where(b => b.Kind != Daily).Skip(KeepOthers)))
                File.Delete(old.Path);
        }

        // The database in use keeps its newest changes in a second file beside it, which is what
        // Entity Framework sets up. A backup has to be complete in one file, so it can be moved
        private static void Copy(string from, string to, string journal)
        {
            using var source = Open(from, SqliteOpenMode.ReadOnly);
            using var target = Open(to, SqliteOpenMode.ReadWriteCreate);
            source.BackupDatabase(target);

            using var command = target.CreateCommand();
            command.CommandText = $"PRAGMA journal_mode = {journal}";
            command.ExecuteScalar();
        }

        // Pooling keeps a file open after it's closed, and then it can't be moved or deleted
        private static SqliteConnection Open(string path, SqliteOpenMode mode)
        {
            var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString());
            connection.Open();
            return connection;
        }
    }
}
