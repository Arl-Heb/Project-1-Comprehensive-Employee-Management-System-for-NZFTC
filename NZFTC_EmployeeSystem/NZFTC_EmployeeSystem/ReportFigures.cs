using System;
using System.Collections.Generic;
using System.Linq;
using NZFTC_EmployeeSystem.Models;

namespace NZFTC_EmployeeSystem
{
    /// <summary>A name with a number beside it, for one bar of a chart.</summary>
    public record Figure(string Name, decimal Value);

    /// <summary>
    /// The sums behind the Reports page for one calendar year. They are kept away from
    /// the page itself so they can be tested.
    /// </summary>
    public class ReportFigures
    {
        public int Year { get; }

        public List<Figure> PayByMonth { get; }
        public List<Figure> LeaveByType { get; }
        public List<Figure> ExpensesByCategory { get; }

        public decimal TotalPay => PayByMonth.Sum(f => f.Value);
        public decimal TotalLeaveDays => LeaveByType.Sum(f => f.Value);
        public decimal TotalExpenses => ExpensesByCategory.Sum(f => f.Value);

        public ReportFigures(int year, IEnumerable<Payslip> payslips, IEnumerable<LeaveRequest> leave, IEnumerable<ExpenseClaim> claims)
        {
            Year = year;

            // A week that runs over two months counts in the month it ends, which is when it's paid
            var pay = payslips
                .Where(p => p.PayPeriodEnd.Year == year)
                .GroupBy(p => p.PayPeriodEnd.Month)
                .ToDictionary(month => month.Key, month => month.Sum(p => p.GrossSalary));

            PayByMonth = Enumerable.Range(1, 12)
                .Select(month => new Figure(new DateTime(year, month, 1).ToString("MMMM"), pay.GetValueOrDefault(month)))
                .ToList();

            LeaveByType = leave
                .Where(l => l.Status == "Approved")
                .GroupBy(l => l.LeaveType)
                .Select(type => new Figure(type.Key, type.Sum(l => DaysInYear(l, year))))
                .Where(f => f.Value > 0)
                .OrderByDescending(f => f.Value)
                .ToList();

            ExpensesByCategory = claims
                .Where(c => c.Status == "Approved" && c.SpentOn.Year == year)
                .GroupBy(c => c.Category)
                .Select(category => new Figure(category.Key, category.Sum(c => c.Amount)))
                .OrderByDescending(f => f.Value)
                .ToList();
        }

        // Leave over New Year is split, so each year only counts its own days
        private static int DaysInYear(LeaveRequest leave, int year)
        {
            var start = leave.StartDate.Year < year ? new DateTime(year, 1, 1) : leave.StartDate;
            var end = leave.EndDate.Year > year ? new DateTime(year, 12, 31) : leave.EndDate;
            return WorkCalendar.WorkingDays(start, end);
        }

        /// <summary>A round number at or above the biggest bar, for the top of the chart.</summary>
        public static decimal RoundUp(decimal biggest)
        {
            if (biggest <= 0)
                return 1;

            decimal step = 1;
            while (step * 10 < biggest)
                step *= 10;

            foreach (decimal times in new[] { 1m, 2m, 4m, 6m, 8m, 10m })
            {
                if (step * times >= biggest)
                    return step * times;
            }
            return step * 10;
        }
    }
}
