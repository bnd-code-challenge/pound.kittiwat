using Banking.Accounts.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Accounts.Infrastructure.Tests.Persistence;

public class DatabaseRegistrationTests
{
    private static ServiceProvider BuildProvider(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddLogging().AddAccountsInfrastructure(configuration).BuildServiceProvider();
    }

    [Fact]
    public void InMemory_IsDefault_ForBothContexts()
    {
        using var provider = BuildProvider([]);
        using var scope = provider.CreateScope();

        var write = scope.ServiceProvider.GetRequiredService<AccountsDbContext>();
        var read = scope.ServiceProvider.GetRequiredService<AccountsReadDbContext>();

        Assert.True(write.Database.IsInMemory());
        Assert.True(read.Database.IsInMemory());
    }

    [Fact]
    public async Task ReadContext_IsNoTracking_AndCannotSave()
    {
        using var provider = BuildProvider([]);
        using var scope = provider.CreateScope();
        var read = scope.ServiceProvider.GetRequiredService<AccountsReadDbContext>();

        Assert.Equal(QueryTrackingBehavior.NoTracking, read.ChangeTracker.QueryTrackingBehavior);
        Assert.Throws<InvalidOperationException>(() => read.SaveChanges());
        await Assert.ThrowsAsync<InvalidOperationException>(() => read.SaveChangesAsync());
    }

    [Fact]
    public void SqlServer_UsesPrimaryForWrites_AndReadOnlyReplicaForReads()
    {
        using var provider = BuildProvider(new()
        {
            ["Database:Provider"] = "SqlServer",
            ["ConnectionStrings:Primary"] = "Server=primary.db;Database=Banking;",
            ["ConnectionStrings:Replica"] = "Server=replica.db;Database=Banking;",
        });
        using var scope = provider.CreateScope();

        var write = new SqlConnectionStringBuilder(scope.ServiceProvider.GetRequiredService<AccountsDbContext>().Database.GetConnectionString());
        var read = new SqlConnectionStringBuilder(scope.ServiceProvider.GetRequiredService<AccountsReadDbContext>().Database.GetConnectionString());

        Assert.Equal("primary.db", write.DataSource);
        Assert.Equal(ApplicationIntent.ReadWrite, write.ApplicationIntent);
        Assert.Equal("replica.db", read.DataSource);
        Assert.Equal(ApplicationIntent.ReadOnly, read.ApplicationIntent);
    }

    [Theory]
    [InlineData("Primary")]
    [InlineData("Replica")]
    public void SqlServer_MissingConnectionString_FailsAtStartup(string missing)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Database:Provider"] = "SqlServer",
            ["ConnectionStrings:Primary"] = "Server=primary.db;",
            ["ConnectionStrings:Replica"] = "Server=replica.db;",
        };
        settings.Remove($"ConnectionStrings:{missing}");

        var ex = Assert.Throws<InvalidOperationException>(() => BuildProvider(settings));
        Assert.Contains(missing, ex.Message);
    }
}
