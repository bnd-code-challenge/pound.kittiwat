using System;
using System.Collections.Generic;

namespace Banking.Accounts.Domain.Entities;

public partial class Transaction
{
    public Guid Id { get; set; }

    public Guid AccountId { get; set; }

    public string Type { get; set; } = null!;

    public decimal Amount { get; set; }

    public decimal Fee { get; set; }

    public decimal NetAmount { get; set; }

    public decimal BalanceAfter { get; set; }

    public Guid? TransferId { get; set; }

    public Guid? CounterpartyAccountId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public virtual Account Account { get; set; } = null!;
}
