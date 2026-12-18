namespace Banking.Accounts.Domain.Entities;

// Hand-written part of the scaffolded Customer entity. Not overwritten by re-scaffolding.
public partial class Customer
{
    public static Customer Create(string firstName, string lastName, DateTime nowUtc) => new()
    {
        Id = Guid.CreateVersion7(),
        FirstName = firstName.Trim(),
        LastName = lastName.Trim(),
        CreatedAtUtc = nowUtc,
    };
}
