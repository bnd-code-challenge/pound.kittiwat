using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

// Hand-written part of the scaffolded context. Not overwritten by re-scaffolding.
// Write side: connected to the PRIMARY database.
public partial class AccountsDbContext
{
    /// <summary>Lets <see cref="AccountsReadDbContext"/> reuse the scaffolded model with its own options.</summary>
    protected AccountsDbContext(DbContextOptions options)
        : base(options)
    {
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        // All *Utc columns are datetime2 in UTC: mark values read back from SQL Server as UTC.
        foreach (var property in modelBuilder.Model.GetEntityTypes()
                     .SelectMany(e => e.GetProperties())
                     .Where(p => p.ClrType == typeof(DateTime)))
        {
            property.SetValueConverter(new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
                v => v,
                v => DateTime.SpecifyKind(v, DateTimeKind.Utc)));
        }
    }
}
