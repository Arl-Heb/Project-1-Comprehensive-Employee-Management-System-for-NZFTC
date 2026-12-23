using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class WeeklyPayTests
{
    [Fact]
    public void AWeekIsOneFiftySecondOfTheSalary()
    {
        var pay = WeeklyPay.From(80000m, 30m);
        Assert.Equal(1538.46m, pay.Gross);
        Assert.Equal(461.54m, pay.Tax);
        Assert.Equal(1076.92m, pay.Net);
    }

    [Theory]
    [InlineData(80000, 30)]
    [InlineData(62000, 17.5)]
    [InlineData(47500, 10.5)]
    public void TheRatesCanBeReadBackOffAPayslip(double salary, double taxRate)
    {
        var pay = WeeklyPay.From((decimal)salary, (decimal)taxRate);
        Assert.Equal((decimal)taxRate, WeeklyPay.TaxRate(pay.Gross, pay.Tax));
        Assert.Equal(Math.Round((decimal)salary / 52m / 40m, 2), WeeklyPay.HourlyRate(pay.Gross));
    }

    [Fact]
    public void NoPayMeansNoTaxRate()
    {
        Assert.Equal(0m, WeeklyPay.TaxRate(0m, 0m));
    }
}
