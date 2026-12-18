using System;
using System.Collections.Generic;

namespace Banking.Accounts.Domain.Entities;

public partial class FeeSetting
{
    public string TransactionType { get; set; } = null!;

    public decimal Rate { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}
