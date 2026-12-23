using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// EnsureCreated only builds a database that isn't there yet, so an employee.db from
    /// an earlier version never gets tables that were added later. This adds the missing
    /// ones and leaves everything already in the file alone.
    /// </summary>
    public static class NewTables
    {
        public static void AddMissing(AppDbContext db)
        {
            var existing = db.Database
                .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
                .ToHashSet();

            var missing = db.Model.GetEntityTypes()
                .Select(e => e.GetTableName()!)
                .Where(table => !existing.Contains(table))
                .ToList();

            if (missing.Count == 0)
                return;

            // All or nothing, so a half finished table can't be left behind
            using var transaction = db.Database.BeginTransaction();
            using var command = db.Database.GetDbConnection().CreateCommand();

            foreach (var statement in StatementsFor(missing, db.Database.GenerateCreateScript()))
            {
                command.CommandText = statement;
                command.ExecuteNonQuery();
            }
            transaction.Commit();
        }

        // Entity Framework can write out the script for the whole database.
        // Only the parts about the missing tables are used.
        private static IEnumerable<string> StatementsFor(List<string> tables, string script)
        {
            foreach (var part in script.Replace("\r\n", "\n").Split(";\n"))
            {
                var statement = part.Trim();
                if (tables.Any(t => statement.StartsWith($"CREATE TABLE \"{t}\"") ||
                                    statement.StartsWith($"INSERT INTO \"{t}\"") ||
                                    (statement.StartsWith("CREATE ") && statement.Contains($" ON \"{t}\""))))
                    yield return statement;
            }
        }
    }
}
