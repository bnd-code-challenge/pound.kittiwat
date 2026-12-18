namespace Banking.Accounts.Domain.Common;

/// <summary>Values of accounts.Transactions.Type.</summary>
public static class TransactionTypes
{
    public const string Deposit = "Deposit";
    public const string TransferOut = "TransferOut";
    public const string TransferIn = "TransferIn";
}

/// <summary>Keys of accounts.FeeSettings.TransactionType.</summary>
public static class FeeTypes
{
    public const string Deposit = "Deposit";
    public const string Transfer = "Transfer";
}
