using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// EnsureCreated only builds a database that isn't there yet, so an employee.db from
    /// an earlier version never gets tables that were added later. This adds the missing
    /// ones, and any missing columns that are allowed to be empty. Everything already in
    /// the file is left alone.
    /// </summary>
    public static class NewTables
    {
        public static void AddMissing(AppDbContext db)
        {
            var existing = db.Database
                .SqlQueryRaw<string>("SELECT name AS Value FROM sqlite_master WHERE type = 'table'")
                .ToHashSet();

            AddMissingColumns(db, existing);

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

        private static void AddMissingColumns(AppDbContext db, HashSet<string> tables)
        {
            foreach (var entity in db.Model.GetEntityTypes().Where(e => tables.Contains(e.GetTableName()!)))
            {
                string table = entity.GetTableName()!;
                var existing = db.Database
                    .SqlQuery<string>($"SELECT name AS Value FROM pragma_table_info({table})")
                    .ToHashSet();

                foreach (var column in entity.GetProperties().Where(p => p.IsNullable && !existing.Contains(p.GetColumnName())))
                {
                    // The names come from the classes in Models, never from anything typed in
                    string statement = $"ALTER TABLE \"{table}\" ADD COLUMN \"{column.GetColumnName()}\" {column.GetColumnType()} NULL";
                    db.Database.ExecuteSqlRaw(statement);
                }
            }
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
