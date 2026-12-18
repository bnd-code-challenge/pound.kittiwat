using System.Globalization;
using Banking.Accounts.Domain.Accounts;
using Banking.Accounts.Domain.Common;
using Banking.Accounts.Domain.Fees;
using Banking.Accounts.Domain.Entities;

namespace Banking.Accounts.Domain.Tests.Accounts;

public class AccountTests
{
    private const decimal Rate = 0.001m; // 0.1%
    private static readonly DateTime Now = new(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

    private static Account NewAccount(decimal initialDeposit = 0)
    {
        var account = Account.Open(Guid.NewGuid(), "NL91ABNA0417164300", Now);
        if (initialDeposit > 0)
        {
            account.Deposit(initialDeposit, 0m, Now);
        }

        return account;
    }

    [Fact]
    public void Open_CreatesEurAccountWithZeroBalance()
    {
        var account = NewAccount();

        Assert.Equal(Currencies.Eur, account.Currency);
        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Deposit_1000_ChargesFeeOf1_AndCredits999()
    {
        var account = NewAccount();

        var result = account.Deposit(1000m, Rate, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TransactionTypes.Deposit, result.Value.Type);
        Assert.Equal(1000m, result.Value.Amount);
        Assert.Equal(1m, result.Value.Fee);
        Assert.Equal(999m, result.Value.NetAmount);
        Assert.Equal(999m, result.Value.BalanceAfter);
        Assert.Equal(999m, account.Balance);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10.555")]
    public void Deposit_InvalidAmount_IsRejected(string amount)
    {
        var account = NewAccount();

        var result = account.Deposit(decimal.Parse(amount, CultureInfo.InvariantCulture), Rate, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Equal(0m, account.Balance);
    }

    [Theory]
    [InlineData("15.55", "0.02")]   // 0.01555 -> 0.02
    [InlineData("15.00", "0.02")]   // 0.015   -> 0.02 (half away from zero)
    [InlineData("14.00", "0.01")]   // 0.014   -> 0.01
    [InlineData("1.00", "0.00")]    // 0.001   -> 0.00
    public void Fee_IsRoundedTo2Decimals(string amount, string expectedFee)
    {
        Assert.Equal(decimal.Parse(expectedFee, CultureInfo.InvariantCulture), FeeCalculator.Calculate(decimal.Parse(amount, CultureInfo.InvariantCulture), Rate));
    }

    [Fact]
    public void Transfer_1000_SenderPays1000_ReceiverGets999()
    {
        var from = NewAccount(initialDeposit: 2000m);
        var to = NewAccount();

        var result = from.TransferTo(to, 1000m, Rate, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(1000m, from.Balance);
        Assert.Equal(999m, to.Balance);

        var (transferId, outgoing, incoming) = result.Value;
        Assert.Equal(TransactionTypes.TransferOut, outgoing.Type);
        Assert.Equal(0m, outgoing.Fee);
        Assert.Equal(1000m, outgoing.NetAmount);
        Assert.Equal(TransactionTypes.TransferIn, incoming.Type);
        Assert.Equal(1m, incoming.Fee);
        Assert.Equal(999m, incoming.NetAmount);
        Assert.Equal(transferId, outgoing.TransferId);
        Assert.Equal(transferId, incoming.TransferId);
        Assert.Equal(to.Id, outgoing.CounterpartyAccountId);
        Assert.Equal(from.Id, incoming.CounterpartyAccountId);
    }

    [Fact]
    public void Transfer_InsufficientFunds_IsRejected_AndNothingChanges()
    {
        var from = NewAccount(initialDeposit: 100m);
        var to = NewAccount();

        var result = from.TransferTo(to, 100.01m, Rate, Now);

        Assert.Equal(AccountErrors.InsufficientFunds, result.Error);
        Assert.Equal(100m, from.Balance);
        Assert.Equal(0m, to.Balance);
    }

    [Fact]
    public void Transfer_WholeBalance_IsAllowed()
    {
        var from = NewAccount(initialDeposit: 100m);

        var result = from.TransferTo(NewAccount(), 100m, Rate, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(0m, from.Balance);
    }

    [Fact]
    public void Transfer_ToSameAccount_IsRejected()
    {
        var account = NewAccount(initialDeposit: 100m);

        var result = account.TransferTo(account, 10m, Rate, Now);

        Assert.Equal(AccountErrors.SameAccount, result.Error);
    }
}
