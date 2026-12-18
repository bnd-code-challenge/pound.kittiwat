using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

/// <summary>
/// Read side. Connected to the REPLICA database. Used by queries only:
/// no change tracking, and saving is not allowed.
/// </summary>
public sealed class AccountsReadDbContext : DbContext
{
    public AccountsReadDbContext(DbContextOptions<AccountsReadDbContext> options)
        : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) => AccountsDbContext.ConfigureModel(modelBuilder);

    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new InvalidOperationException("The read database context is read-only.");

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("The read database context is read-only.");
}
