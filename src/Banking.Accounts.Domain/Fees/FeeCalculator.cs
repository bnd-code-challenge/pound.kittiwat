using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Domain.Fees;

public static class FeeCalculator
{
    /// <summary>System-calculated fee, rounded to 2 decimals (half away from zero). E.g. 0.1% of 15.55 = 0.02.</summary>
    public static decimal Calculate(decimal amount, decimal rate) =>
        Math.Round(amount * rate, AmountRules.MaxDecimals, MidpointRounding.AwayFromZero);
}
