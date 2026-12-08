using Application.Services;
using Xunit;

namespace UnitTests;

public class LoanTests
{
    [Theory]
    [InlineData(6)]
    [InlineData(12)]
    [InlineData(60)]
    public void SchedulePaysCapital(int months)
    {
        var date = new DateTime(2026, 1, 15);
        var rows = LoanMath.Schedule(100000m, 12m, months, date);
        Assert.Equal(months, rows.Count);
        Assert.Equal(100000m, rows.Sum(x => x.Principal));
        Assert.Equal(0m, rows.Last().RemainingPrincipal);
        Assert.Equal(date.AddMonths(months), rows.Last().DueDate);
        Assert.All(rows, x => Assert.Equal(x.Principal + x.Interest, x.Amount));
    }

    [Fact]
    public void FrenchPayment()
    {
        var rows = LoanMath.Schedule(100000m, 12m, 12, DateTime.Today);
        Assert.Equal(8884.88m, rows[0].Amount);
        Assert.Equal(1000m, rows[0].Interest);
        Assert.Equal(7884.88m, rows[0].Principal);
    }

    [Fact]
    public void ZeroRate()
    {
        var rows = LoanMath.Schedule(12000m, 0m, 12, DateTime.Today);
        Assert.All(rows, x => { Assert.Equal(1000m, x.Amount); Assert.Equal(0m, x.Interest); });
    }

    [Fact]
    public void MoneyRoundsToCents() => Assert.Equal(1.01m, LoanMath.Money(1.005m));
}