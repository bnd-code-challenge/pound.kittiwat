using Banking.Accounts.Domain.Entities;

namespace Banking.Accounts.Domain.Accounts;

public sealed record TransferResult(Guid TransferId, Transaction Outgoing, Transaction Incoming);
