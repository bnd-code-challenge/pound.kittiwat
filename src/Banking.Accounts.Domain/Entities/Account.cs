using System;
using System.Collections.Generic;

namespace Banking.Accounts.Domain.Entities;

public partial class Account
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string Iban { get; set; } = null!;

    public string Currency { get; set; } = null!;

    public decimal Balance { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Customer Customer { get; set; } = null!;

    public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
