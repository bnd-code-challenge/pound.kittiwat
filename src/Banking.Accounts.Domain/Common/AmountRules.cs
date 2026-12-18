namespace Banking.Accounts.Domain.Common;

public static class AmountRules
{
    public const int MaxDecimals = 2;

    public static bool HasValidScale(decimal amount) => decimal.Round(amount, MaxDecimals) == amount;

    public static Result Validate(decimal amount)
    {
        if (amount <= 0)
        {
            return Error.Validation("Amount.NotPositive", "Amount must be greater than 0.");
        }

        if (!HasValidScale(amount))
        {
            return Error.Validation("Amount.TooManyDecimals", $"Amount must not have more than {MaxDecimals} decimal places.");
        }

        return Result.Success();
    }
}
