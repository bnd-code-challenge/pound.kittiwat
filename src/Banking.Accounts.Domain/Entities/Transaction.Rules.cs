namespace Banking.Accounts.Domain.Entities;

// Hand-written part of the scaffolded Transaction entity (append-only ledger row).
public partial class Transaction
{
    internal static Transaction Create(
        Guid accountId,
        string type,
        decimal amount,
        decimal fee,
        decimal balanceAfter,
        DateTime nowUtc,
        Guid? transferId = null,
        Guid? counterpartyAccountId = null) => new()
    {
        Id = Guid.CreateVersion7(),
        AccountId = accountId,
        Type = type,
        Amount = amount,
        Fee = fee,
        NetAmount = amount - fee,
        BalanceAfter = balanceAfter,
        TransferId = transferId,
        CounterpartyAccountId = counterpartyAccountId,
        CreatedAtUtc = nowUtc,
    };
}
