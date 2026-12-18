using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Infrastructure.Iban;
using Banking.Accounts.Infrastructure.Persistence;
using Banking.Accounts.Infrastructure.Persistence.Repositories;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Banking.Accounts.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddAccountsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(DatabaseOptions.SectionName).Get<DatabaseOptions>() ?? new DatabaseOptions();
        services.AddSingleton(Options.Create(options));

        switch (options.Provider)
        {
            case DatabaseProvider.InMemory:
                AddInMemory(services, options);
                break;
            case DatabaseProvider.SqlServer:
                AddSqlServer(services, configuration);
                break;
            default:
                throw new InvalidOperationException($"Unsupported database provider '{options.Provider}'.");
        }

        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
        services.AddScoped(typeof(IReadRepository<>), typeof(ReadRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IIbanGenerator, LocalNlIbanGenerator>();

        return services;
    }

    private static void AddInMemory(IServiceCollection services, DatabaseOptions options)
    {
        // Both contexts share one in-memory store, so reads see writes (simulates primary + replica).
        var root = new InMemoryDatabaseRoot();
        services.AddDbContext<AccountsDbContext>(o => o.UseInMemoryDatabase(options.InMemoryDatabaseName, root));
        services.AddDbContext<AccountsReadDbContext>(o => o
            .UseInMemoryDatabase(options.InMemoryDatabaseName, root)
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
    }

    private static void AddSqlServer(IServiceCollection services, IConfiguration configuration)
    {
        var primary = RequiredConnectionString(configuration, "Primary");
        var replica = new SqlConnectionStringBuilder(RequiredConnectionString(configuration, "Replica"))
        {
            // Routes to a readable secondary (Azure SQL / Always On availability groups).
            ApplicationIntent = ApplicationIntent.ReadOnly,
        }.ConnectionString;

        services.AddDbContext<AccountsDbContext>(o => o.UseSqlServer(primary, sql => sql.EnableRetryOnFailure()));

        services.AddDbContext<AccountsReadDbContext>(o => o
            .UseSqlServer(replica, sql => sql.EnableRetryOnFailure())
            .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
    }

    private static string RequiredConnectionString(IConfiguration configuration, string name) =>
        configuration.GetConnectionString(name) is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException(
                $"Connection string '{name}' is missing. Set ConnectionStrings:{name} (Key Vault secret 'ConnectionStrings--{name}').");
}
