using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Banking.Accounts.Infrastructure.Persistence;

public static class DatabaseInitializer
{
    /// <summary>
    /// In-memory: seeds fee settings (same values as database/schema.sql).
    /// SQL Server: does nothing. The schema is created by database/schema.sql.
    /// </summary>
    public static async Task InitializeAccountsDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var options = services.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        if (options.Provider != DatabaseProvider.InMemory)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (await db.FeeSettings.AnyAsync(cancellationToken))
        {
            return;
        }

        logger.LogInformation("Seeding in-memory fee settings (deposit 0.1%, transfer 0.1%)");
        var now = DateTime.UtcNow;
        db.FeeSettings.AddRange(
            new FeeSetting { TransactionType = FeeTypes.Deposit, Rate = 0.001m, UpdatedAtUtc = now },
            new FeeSetting { TransactionType = FeeTypes.Transfer, Rate = 0.001m, UpdatedAtUtc = now });
        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded in-memory fee settings");
    }
}
