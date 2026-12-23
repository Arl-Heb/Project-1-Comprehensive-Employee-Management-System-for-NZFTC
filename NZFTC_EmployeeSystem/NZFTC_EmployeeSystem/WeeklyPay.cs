using System;

namespace NZFTC_EmployeeSystem
{
    // The pay for one week, worked out from a yearly salary and a flat tax rate.
    // Every payslip in the app is made here so they always use the same sums.
    public record WeeklyPay(decimal Gross, decimal Tax, decimal Net)
    {
        public const decimal Hours = 40m;   // Standard week

        public static WeeklyPay From(decimal yearlySalary, decimal taxRate)
        {
            decimal gross = Math.Round(yearlySalary / 52m, 2, MidpointRounding.AwayFromZero);
            decimal tax = Math.Round(gross * (taxRate / 100m), 2, MidpointRounding.AwayFromZero);
            return new WeeklyPay(gross, tax, gross - tax);
        }

        // Read the rates back off the payslip itself. Someone's salary may have changed
        // since, and an old payslip has to keep showing what it was at the time.
        public static decimal HourlyRate(decimal gross) =>
            Math.Round(gross / Hours, 2, MidpointRounding.AwayFromZero);

        public static decimal TaxRate(decimal gross, decimal tax) =>
            gross == 0 ? 0 : Math.Round(tax / gross * 100m, 1, MidpointRounding.AwayFromZero);
    }
}
