using System;
using System.Collections.Generic;

namespace Banking.Accounts.Domain.Entities;

public partial class Customer
{
    public Guid Id { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; }

    public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
}
