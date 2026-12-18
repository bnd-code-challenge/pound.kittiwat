using Banking.Accounts.Infrastructure.Iban;

namespace Banking.Accounts.Infrastructure.Tests.Iban;

public class LocalNlIbanGeneratorTests
{
    [Fact]
    public void Generate_ProducesValidDutchIbans()
    {
        var generator = new LocalNlIbanGenerator();

        for (var i = 0; i < 500; i++)
        {
            var iban = generator.Generate();

            Assert.Equal(18, iban.Length);
            Assert.StartsWith("NL", iban);
            Assert.All(iban[4..8], c => Assert.True(char.IsAsciiLetterUpper(c)));
            Assert.All(iban[8..], c => Assert.True(char.IsAsciiDigit(c)));
            Assert.True(LocalNlIbanGenerator.IsValid(iban), $"Invalid checksum: {iban}");
            Assert.True(LocalNlIbanGenerator.PassesElfproef(iban[8..]), $"Fails elfproef: {iban}");
        }
    }

    [Theory]
    [InlineData("NL91ABNA0417164300", true)]   // well-known valid example
    [InlineData("NL92ABNA0417164300", false)]  // wrong check digits
    public void IsValid_ChecksMod97(string iban, bool expected)
    {
        Assert.Equal(expected, LocalNlIbanGenerator.IsValid(iban));
    }

    [Fact]
    public void CheckDigits_MatchKnownExample()
    {
        Assert.Equal("91", LocalNlIbanGenerator.CalculateCheckDigits("NL", "ABNA0417164300"));
    }
}
