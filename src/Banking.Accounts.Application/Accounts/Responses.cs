using Banking.Accounts.Domain.Entities;

namespace Banking.Accounts.Application.Accounts;

public sealed record AccountResponse(
    Guid Id,
    Guid CustomerId,
    string FirstName,
    string LastName,
    string Iban,
    string Currency,
    decimal Balance,
    DateTime CreatedAtUtc);

public sealed record TransactionResponse(
    Guid Id,
    Guid AccountId,
    string Type,
    decimal Amount,
    decimal Fee,
    decimal NetAmount,
    decimal BalanceAfter,
    DateTime CreatedAtUtc)
{
    public static TransactionResponse From(Transaction t) =>
        new(t.Id, t.AccountId, t.Type, t.Amount, t.Fee, t.NetAmount, t.BalanceAfter, t.CreatedAtUtc);
}

public sealed record TransferResponse(
    Guid TransferId,
    Guid FromAccountId,
    Guid ToAccountId,
    decimal Amount,
    decimal Fee,
    decimal NetAmount,
    decimal FromBalanceAfter,
    DateTime CreatedAtUtc);
