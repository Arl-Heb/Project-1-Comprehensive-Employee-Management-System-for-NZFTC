using Xunit;

namespace NZFTC_EmployeeSystem.Tests;

public class ExpenseRulesTests
{
    private static readonly DateTime Today = new DateTime(2026, 12, 23);

    private static string? Check(string? category = "Travel", string? amount = "20", DateTime? spentOn = null,
        string? description = "Bus to a client", bool hasReceipt = false) =>
        ExpenseRules.Problem(category, amount, spentOn ?? Today, description, hasReceipt, Today);

    [Theory]
    [InlineData("45", 45)]
    [InlineData("45.50", 45.5)]
    [InlineData("$45.50", 45.5)]
    [InlineData(" 1,250.00 ", 1250)]
    public void ReadsAmountsHoweverTheyAreTyped(string text, double expected) =>
        Assert.Equal((decimal)expected, ExpenseRules.ReadAmount(text));

    [Theory]
    [InlineData("")]
    [InlineData("lots")]
    [InlineData("0")]
    [InlineData("-20")]
    [InlineData("12.345")]
    [InlineData("10000.01")]
    public void RefusesAmountsThatCannotBePaid(string amount) =>
        Assert.NotNull(Check(amount: amount, hasReceipt: true));

    [Fact]
    public void ReceiptIsOnlyNeededOverFiftyDollars()
    {
        Assert.Null(Check(amount: "50"));
        Assert.NotNull(Check(amount: "50.01"));
        Assert.Null(Check(amount: "50.01", hasReceipt: true));
    }

    [Fact]
    public void DateHasToBeInTheLastYear()
    {
        Assert.NotNull(Check(spentOn: Today.AddDays(1)));
        Assert.NotNull(Check(spentOn: Today.AddYears(-1).AddDays(-1)));
        Assert.Null(Check(spentOn: Today.AddYears(-1)));
    }

    [Fact]
    public void CategoryAndDescriptionAreNeeded()
    {
        Assert.NotNull(Check(category: null));
        Assert.NotNull(Check(description: "  "));
    }
}
