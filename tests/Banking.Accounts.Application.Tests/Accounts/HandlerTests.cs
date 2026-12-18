using Banking.Accounts.Application.Abstractions;
using Banking.Accounts.Application.Accounts.CreateAccount;
using Banking.Accounts.Application.Accounts.Deposit;
using Banking.Accounts.Application.Accounts.GetAccount;
using Banking.Accounts.Application.Accounts.Transfer;
using Banking.Accounts.Application.Tests.Fakes;
using Banking.Accounts.Domain.Accounts;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;

namespace Banking.Accounts.Application.Tests.Accounts;

public class HandlerTests
{
    private readonly FakeRepository<Customer> _customers = new(c => c.Id);
    private readonly FakeRepository<Account> _accounts = new(a => a.Id);
    private readonly FakeRepository<Transaction> _transactions = new(t => t.Id);
    private readonly FakeRepository<FeeSetting> _fees = new(f => f.TransactionType);
    private readonly FakeUnitOfWork _unitOfWork = new();

    private Account SeedAccount(decimal balance = 0)
    {
        var customer = Customer.Create("John", "Doe", DateTime.UtcNow);
        var account = Account.Open(customer.Id, $"NL{_accounts.Items.Count:00}TEST", DateTime.UtcNow);
        account.Customer = customer;
        if (balance > 0)
        {
            account.Deposit(balance, 0m, DateTime.UtcNow);
        }

        _accounts.Items.Add(account);
        return account;
    }

    private void SeedFee(string type, decimal rate) =>
        _fees.Items.Add(new FeeSetting { TransactionType = type, Rate = rate, UpdatedAtUtc = DateTime.UtcNow });

    private DepositCommandHandler DepositHandler() =>
        new(_accounts, _transactions, _fees, _unitOfWork, TimeProvider.System, NullLogger<DepositCommandHandler>.Instance);

    private TransferCommandHandler TransferHandler() =>
        new(_accounts, _transactions, _fees, _unitOfWork, TimeProvider.System, NullLogger<TransferCommandHandler>.Instance);

    private CreateAccountCommandHandler CreateHandler(string iban) =>
        new(new FixedIbanGenerator(iban), _customers, _accounts, _unitOfWork, TimeProvider.System, NullLogger<CreateAccountCommandHandler>.Instance);

    [Fact]
    public async Task CreateAccount_SavesCustomerAndAccount()
    {
        var result = await CreateHandler("NL91ABNA0417164300").Handle(new CreateAccountCommand(" John ", "Doe"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("NL91ABNA0417164300", result.Value.Iban);
        Assert.Equal("John", result.Value.FirstName);
        Assert.Equal(Currencies.Eur, result.Value.Currency);
        Assert.Single(_customers.Items);
        Assert.Single(_accounts.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task CreateAccount_IbanAlwaysTaken_ReturnsConflict()
    {
        var existing = SeedAccount();

        var result = await CreateHandler(existing.Iban).Handle(new CreateAccountCommand("John", "Doe"), CancellationToken.None);

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task GetAccount_ReadsFromReadRepository()
    {
        var account = SeedAccount(balance: 50m);
        var handler = new GetAccountQueryHandler(_accounts, NullLogger<GetAccountQueryHandler>.Instance);

        var result = await handler.Handle(new GetAccountQuery(account.Id), CancellationToken.None);

        Assert.Equal(50m, result.Value.Balance);
        Assert.Equal("John", result.Value.FirstName);
    }

    [Fact]
    public async Task Deposit_UsesFeeFromSettings()
    {
        var account = SeedAccount();
        SeedFee(FeeTypes.Deposit, 0.001m);

        var result = await DepositHandler().Handle(new DepositCommand(account.Id, 1000m), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1m, result.Value.Fee);
        Assert.Equal(999m, account.Balance);
        Assert.Single(_transactions.Items);
    }

    [Fact]
    public async Task Deposit_UnknownAccount_ReturnsNotFound()
    {
        var result = await DepositHandler().Handle(new DepositCommand(Guid.NewGuid(), 10m), CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Deposit_NoFeeConfigured_ReturnsFailure()
    {
        var account = SeedAccount();

        var result = await DepositHandler().Handle(new DepositCommand(account.Id, 10m), CancellationToken.None);

        Assert.Equal("Fee.NotConfigured", result.Error.Code);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Transfer_WritesBothLedgerRows_InOneSave()
    {
        var from = SeedAccount(balance: 2000m);
        var to = SeedAccount();
        SeedFee(FeeTypes.Transfer, 0.001m);

        var result = await TransferHandler().Handle(new TransferCommand(from.Id, to.Id, 1000m), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(999m, result.Value.NetAmount);
        Assert.Equal(1000m, result.Value.FromBalanceAfter);
        Assert.Equal(2, _transactions.Items.Count);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Transfer_InsufficientFunds_SavesNothing()
    {
        var from = SeedAccount(balance: 10m);
        var to = SeedAccount();
        SeedFee(FeeTypes.Transfer, 0.001m);

        var result = await TransferHandler().Handle(new TransferCommand(from.Id, to.Id, 20m), CancellationToken.None);

        Assert.Equal(AccountErrors.InsufficientFunds, result.Error);
        Assert.Empty(_transactions.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    private sealed class FixedIbanGenerator(string iban) : IIbanGenerator
    {
        public string Generate() => iban;
    }
}
