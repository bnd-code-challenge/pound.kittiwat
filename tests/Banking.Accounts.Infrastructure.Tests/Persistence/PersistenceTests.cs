using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using Banking.Accounts.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Accounts.Infrastructure.Tests.Persistence;

public class PersistenceTests : IAsyncLifetime
{
    private ServiceProvider _provider = null!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Database:InMemoryDatabaseName"] = Guid.NewGuid().ToString() })
            .Build();
        _provider = new ServiceCollection().AddLogging().AddAccountsInfrastructure(configuration).BuildServiceProvider();
        await _provider.InitializeAccountsDatabaseAsync();
    }

    public async Task DisposeAsync() => await _provider.DisposeAsync();

    private async Task<Account> SeedAccountAsync()
    {
        var customer = Customer.Create("John", "Doe", DateTime.UtcNow);
        var account = Account.Open(customer.Id, "NL91ABNA0417164300", DateTime.UtcNow);

        using var scope = _provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<IRepository<Customer>>().Add(customer);
        scope.ServiceProvider.GetRequiredService<IRepository<Account>>().Add(account);
        var saved = await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
        Assert.True(saved.IsSuccess);
        return account;
    }

    [Theory]
    [InlineData(FeeTypes.Deposit)]
    [InlineData(FeeTypes.Transfer)]
    public async Task FeeSettings_AreSeededAt0Point1Percent(string feeType)
    {
        using var scope = _provider.CreateScope();
        var fee = await scope.ServiceProvider.GetRequiredService<IRepository<FeeSetting>>().GetByIdAsync(feeType);

        Assert.Equal(0.001m, fee?.Rate);
    }

    [Fact]
    public async Task Repository_FindsByIdAndPredicate()
    {
        var account = await SeedAccountAsync();

        using var scope = _provider.CreateScope();
        var accounts = scope.ServiceProvider.GetRequiredService<IRepository<Account>>();

        Assert.NotNull(await accounts.GetByIdAsync(account.Id));
        Assert.True(await accounts.ExistsAsync(a => a.Iban == account.Iban));
        Assert.Single(await accounts.FindAsync(a => a.CustomerId == account.CustomerId));
    }

    [Fact]
    public async Task ReadRepository_ReadsWithIncludes_WithoutTracking()
    {
        var account = await SeedAccountAsync();

        using var scope = _provider.CreateScope();
        var read = scope.ServiceProvider.GetRequiredService<IReadRepository<Account>>();

        var byId = await read.GetByIdAsync(account.Id);
        var withCustomer = await read.FirstOrDefaultAsync(a => a.Id == account.Id, default, a => a.Customer);

        Assert.NotNull(byId);
        Assert.Equal("John", withCustomer?.Customer.FirstName);
        Assert.Empty(scope.ServiceProvider.GetRequiredService<AccountsReadDbContext>().ChangeTracker.Entries());
    }

    [Fact]
    public async Task ReadRepository_UnknownId_ReturnsNull()
    {
        using var scope = _provider.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<IReadRepository<Account>>().GetByIdAsync(Guid.NewGuid()));
    }
}
