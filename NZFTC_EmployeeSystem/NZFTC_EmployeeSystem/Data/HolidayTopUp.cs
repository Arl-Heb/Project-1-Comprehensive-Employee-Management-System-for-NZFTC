using System;
using System.Linq;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem.Data
{
    /// <summary>
    /// Keeps the Holidays table filled for this year and next year.
    /// The seed data only covers 2025 and 2026, so without this the page runs dry.
    /// </summary>
    public static class HolidayTopUp
    {
        private static readonly DateTime SeededOn = new DateTime(2024, 1, 1);

        public static void Run(AppDbContext db, DateTime today)
        {
            // The first user is recorded as the creator. A brand new database always has one
            var creator = db.Users.OrderBy(u => u.Id).FirstOrDefault();
            if (creator == null)
                return;

            CorrectSeededHolidays(db);

            for (int year = today.Year; year <= today.Year + 1; year++)
            {
                AddPublicHolidays(db, year, creator.Id);
                RepeatCompanyHolidays(db, year, creator.Id);
            }

            db.SaveChanges();
        }

        // Databases made by earlier versions have a few wrong dates and names.
        // Only rows from the seed data are touched, never ones an admin added.
        private static void CorrectSeededHolidays(AppDbContext db)
        {
            foreach (var row in db.Holidays.Where(h => h.CreatedDate == SeededOn).ToList())
            {
                if (row.Name == "Queen's Birthday")
                    row.Name = "King's Birthday";

                row.Description = row.Description
                    .Replace("New Zealand Freight Transport Company", "New Zealand Finance and Trade Company")
                    .Replace("Maori", "Māori");

                var correct = WorkCalendar.ForYear(row.Date.Year)
                    .FirstOrDefault(h => h.Name.Replace(" (observed)", "") == row.Name);
                if (row.Type == "Public" && correct != null && correct.Date != row.Date)
                {
                    row.Name = correct.Name;
                    row.Date = correct.Date;
                    row.Description = correct.Description;
                }
            }
            db.SaveChanges();
        }

        // Only fills a year with no public holidays at all, so one an admin has
        // deleted doesn't come back
        private static void AddPublicHolidays(AppDbContext db, int year, int creatorId)
        {
            if (db.Holidays.Any(h => h.Type == "Public" && h.Date.Year == year))
                return;

            foreach (var holiday in WorkCalendar.ForYear(year))
            {
                db.Holidays.Add(new Holiday
                {
                    Name = holiday.Name,
                    Date = holiday.Date,
                    Type = "Public",
                    Description = holiday.Description,
                    IsRecurring = true,
                    CreatedDate = DateTime.Now,
                    CreatedByUserId = creatorId
                });
            }
        }

        private static void RepeatCompanyHolidays(AppDbContext db, int year, int creatorId)
        {
            var latestOfEach = db.Holidays
                .Where(h => h.Type == "Company" && h.IsRecurring && h.Date.Year < year)
                .ToList()
                .GroupBy(h => h.Name)
                .Select(group => group.OrderBy(h => h.Date).Last());

            foreach (var last in latestOfEach)
            {
                if (db.Holidays.Any(h => h.Name == last.Name && h.Date.Year == year))
                    continue;

                db.Holidays.Add(new Holiday
                {
                    Name = last.Name,
                    Date = last.Date.AddYears(year - last.Date.Year),
                    Type = "Company",
                    Description = last.Description,
                    IsRecurring = true,
                    CreatedDate = DateTime.Now,
                    CreatedByUserId = creatorId
                });
            }
            db.SaveChanges();
        }
    }
}
