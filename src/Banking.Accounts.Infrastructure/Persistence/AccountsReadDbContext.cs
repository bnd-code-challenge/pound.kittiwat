using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

/// <summary>
/// Read side: same scaffolded model, connected to the REPLICA database.
/// No-tracking is set as the default at registration. Saving is not allowed.
/// </summary>
public sealed class AccountsReadDbContext(DbContextOptions<AccountsReadDbContext> options) : AccountsDbContext(options)
{
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("The read database context is read-only.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The read database context is read-only.");
}
