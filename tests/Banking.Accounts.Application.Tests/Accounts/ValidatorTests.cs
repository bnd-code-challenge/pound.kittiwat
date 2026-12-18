using System.Globalization;
using Banking.Accounts.Application.Accounts.CreateAccount;
using Banking.Accounts.Application.Accounts.Deposit;
using Banking.Accounts.Application.Accounts.Transfer;

namespace Banking.Accounts.Application.Tests.Accounts;

public class ValidatorTests
{
    [Theory]
    [InlineData("John", "Doe", true)]
    [InlineData("", "Doe", false)]
    [InlineData("John", " ", false)]
    public void CreateAccount_RequiresNames(string firstName, string lastName, bool expectedValid)
    {
        var result = new CreateAccountCommandValidator().Validate(new CreateAccountCommand(firstName, lastName));
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void CreateAccount_NameLongerThan100_IsInvalid()
    {
        var result = new CreateAccountCommandValidator().Validate(new CreateAccountCommand(new string('a', 101), "Doe"));
        Assert.False(result.IsValid);
    }

    [Theory]
    [InlineData("1000", true)]
    [InlineData("10.55", true)]
    [InlineData("10.555", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    public void Deposit_AmountMustBePositiveWithMax2Decimals(string amount, bool expectedValid)
    {
        var result = new DepositCommandValidator().Validate(new DepositCommand(Guid.NewGuid(), decimal.Parse(amount, CultureInfo.InvariantCulture)));
        Assert.Equal(expectedValid, result.IsValid);
    }

    [Fact]
    public void Transfer_ToSameAccount_IsInvalid()
    {
        var id = Guid.NewGuid();
        var result = new TransferCommandValidator().Validate(new TransferCommand(id, id, 10m));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Transfer_AmountWith3Decimals_IsInvalid()
    {
        var result = new TransferCommandValidator().Validate(new TransferCommand(Guid.NewGuid(), Guid.NewGuid(), 1.001m));
        Assert.False(result.IsValid);
    }
}
