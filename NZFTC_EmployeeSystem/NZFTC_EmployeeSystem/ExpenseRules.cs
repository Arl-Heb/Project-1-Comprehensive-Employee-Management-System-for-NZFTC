using System;
using System.Globalization;

namespace NZFTC_EmployeeSystem
{
    /// <summary>Checks an expense claim before it is sent.</summary>
    public static class ExpenseRules
    {
        public const decimal ReceiptNeededOver = 50m;
        public const decimal BiggestClaim = 10_000m;

        /// <summary>Reads an amount typed as 45, 45.50, $45.50 or 1,250.00.</summary>
        public static decimal? ReadAmount(string? text)
        {
            var newZealand = CultureInfo.GetCultureInfo("en-NZ");
            const NumberStyles allowed = NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands |
                                         NumberStyles.AllowCurrencySymbol | NumberStyles.AllowLeadingWhite |
                                         NumberStyles.AllowTrailingWhite;

            return decimal.TryParse(text, allowed, newZealand, out var amount) ? amount : null;
        }

        /// <summary>Says what is wrong with the claim, or null when it can be sent.</summary>
        public static string? Problem(string? category, string? amountText, DateTime? spentOn,
            string? description, bool hasReceipt, DateTime today)
        {
            if (string.IsNullOrWhiteSpace(category))
                return "Please choose what the money was spent on.";

            var amount = ReadAmount(amountText);
            if (amount == null || amount <= 0)
                return "Please enter the amount in dollars, like 45.50.";
            if (decimal.Round(amount.Value, 2) != amount)
                return "Please enter the amount with no more than two decimal places.";
            if (amount > BiggestClaim)
                return $"Claims over {BiggestClaim:C0} need to be talked through with an admin first.";

            if (spentOn == null)
                return "Please choose the date you spent the money.";
            if (spentOn.Value.Date > today.Date)
                return "The date can't be in the future.";
            if (spentOn.Value.Date < today.Date.AddYears(-1))
                return "Claims have to be made within a year of spending the money.";

            if (string.IsNullOrWhiteSpace(description))
                return "Please say what you bought and why.";

            if (amount > ReceiptNeededOver && !hasReceipt)
                return $"Please attach a receipt. One is needed for anything over {ReceiptNeededOver:C0}.";

            return null;
        }
    }
}
