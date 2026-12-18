using Banking.Accounts.Domain.Common;

namespace Banking.Accounts.Application.Common;

internal static class FeeErrors
{
    public static Error NotConfigured(string feeType) =>
        Error.Failure("Fee.NotConfigured", $"No fee is configured for '{feeType}'.");
}
