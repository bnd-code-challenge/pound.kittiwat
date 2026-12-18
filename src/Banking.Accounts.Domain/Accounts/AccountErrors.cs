using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Domain.Accounts;

public static class AccountErrors
{
    public static Error NotFound(Guid accountId) =>
        Error.NotFound("Account.NotFound", $"Account '{accountId}' was not found.");

    public static readonly Error InsufficientFunds =
        Error.Validation("Account.InsufficientFunds", "The account balance is too low for this transfer.");

    public static readonly Error SameAccount =
        Error.Validation("Account.SameAccount", "Cannot transfer to the same account.");

    public static readonly Error CurrencyMismatch =
        Error.Validation("Account.CurrencyMismatch", "Both accounts must use the same currency.");
}
