using Domain.Entities;

namespace Application.Services;

public static class LoanMath
{
    public static decimal Money(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    public static List<Installment> Schedule(decimal principal, decimal annualRate, int months, DateTime date)
    {
        var rate = annualRate / 1200m;
        var factor = rate == 0 ? 0 : (decimal)Math.Pow(1 + (double)rate, -months);
        var payment = Money(rate == 0 ? principal / months : principal * rate / (1 - factor));
        var list = new List<Installment>();
        for (var i = 1; i <= months; i++)
        {
            var interest = Money(principal * rate);
            var capital = i == months ? principal : Math.Min(principal, Money(payment - interest));
            principal = Money(principal - capital);
            list.Add(new Installment { Number = i, DueDate = date.AddMonths(i), Principal = capital, Interest = interest, Amount = capital + interest, RemainingPrincipal = principal });
        }
        return list;
    }
}