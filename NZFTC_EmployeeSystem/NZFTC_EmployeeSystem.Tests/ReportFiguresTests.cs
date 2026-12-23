using NZFTC_EmployeeSystem.Models;
using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class ReportFiguresTests
{
    private static ReportFigures For(int year, Payslip[]? payslips = null, LeaveRequest[]? leave = null, ExpenseClaim[]? claims = null) =>
        new(year, payslips ?? [], leave ?? [], claims ?? []);

    [Fact]
    public void PayCountsInTheMonthTheWeekEnds()
    {
        var figures = For(2026, payslips:
        [
            new Payslip { PayPeriodStart = new(2026, 3, 30), PayPeriodEnd = new(2026, 4, 5), GrossSalary = 1000 },
            new Payslip { PayPeriodStart = new(2026, 4, 6), PayPeriodEnd = new(2026, 4, 12), GrossSalary = 1000 },
            new Payslip { PayPeriodStart = new(2025, 4, 7), PayPeriodEnd = new(2025, 4, 13), GrossSalary = 9999 }
        ]);

        Assert.Equal(12, figures.PayByMonth.Count);
        Assert.Equal(0, figures.PayByMonth[2].Value);
        Assert.Equal(2000, figures.PayByMonth[3].Value);
        Assert.Equal(2000, figures.TotalPay);
    }

    [Fact]
    public void LeaveOverNewYearIsSplitBetweenTheYears()
    {
        // Working days are 29, 30, 31 December, then 5 January. The rest is holidays and a weekend
        LeaveRequest[] leave =
        [
            new LeaveRequest { LeaveType = "Annual Leave", Status = "Approved", StartDate = new(2026, 12, 29), EndDate = new(2027, 1, 5) }
        ];

        Assert.Equal(3, For(2026, leave: leave).TotalLeaveDays);
        Assert.Equal(1, For(2027, leave: leave).TotalLeaveDays);
        Assert.Empty(For(2025, leave: leave).LeaveByType);
    }

    [Fact]
    public void OnlyApprovedClaimsAndLeaveCount()
    {
        var figures = For(2026,
            leave: [new LeaveRequest { LeaveType = "Sick Leave", Status = "Pending", StartDate = new(2026, 5, 4), EndDate = new(2026, 5, 5) }],
            claims:
            [
                new ExpenseClaim { Category = "Travel", Status = "Approved", Amount = 40, SpentOn = new(2026, 5, 4) },
                new ExpenseClaim { Category = "Travel", Status = "Rejected", Amount = 500, SpentOn = new(2026, 5, 4) }
            ]);

        Assert.Equal(0, figures.TotalLeaveDays);
        Assert.Equal(40, figures.TotalExpenses);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(37, 40)]
    [InlineData(41_250, 60_000)]
    [InlineData(100_000, 100_000)]
    public void ChartTopIsARoundNumber(int biggest, int expected) =>
        Assert.Equal(expected, ReportFigures.RoundUp(biggest));
}
