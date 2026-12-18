using System.Security.Cryptography;
using System.Text;
using Banking.Accounts.Application.Abstractions;

namespace Banking.Accounts.Infrastructure.Iban;

/// <summary>
/// Generates valid Dutch IBANs locally, in the same format as randomiban.dev/nl:
/// NL + 2 check digits (mod-97) + 4-letter bank code + 10-digit account number (passes the "elfproef").
/// Example: NL91ABNA0417164300.
/// </summary>
internal sealed class LocalNlIbanGenerator : IIbanGenerator
{
    private const string CountryCode = "NL";

    private static readonly string[] BankCodes = ["ABNA", "INGB", "RABO", "SNSB", "ASNB", "TRIO", "KNAB", "BUNQ", "RBRB"];

    public string Generate()
    {
        var bankCode = BankCodes[RandomNumberGenerator.GetInt32(BankCodes.Length)];
        var bban = bankCode + GenerateAccountNumber();
        return CountryCode + CalculateCheckDigits(CountryCode, bban) + bban;
    }

    internal static string CalculateCheckDigits(string countryCode, string bban)
    {
        var remainder = Mod97(bban + countryCode + "00");
        return (98 - remainder).ToString("00");
    }

    /// <summary>ISO 13616: move the first 4 characters to the end, letters A-Z → 10-35, then mod 97 must be 1.</summary>
    internal static bool IsValid(string iban) =>
        iban.Length >= 5 && Mod97(iban[4..] + iban[..4]) == 1;

    internal static bool PassesElfproef(string accountNumber)
    {
        var sum = 0;
        for (var i = 0; i < accountNumber.Length; i++)
        {
            sum += (accountNumber[i] - '0') * (accountNumber.Length - i);
        }

        return sum % 11 == 0;
    }

    private static string GenerateAccountNumber()
    {
        while (true)
        {
            var digits = new StringBuilder(10);
            for (var i = 0; i < 10; i++)
            {
                digits.Append((char)('0' + RandomNumberGenerator.GetInt32(10)));
            }

            var candidate = digits.ToString();
            if (candidate[0] != '0' && PassesElfproef(candidate))
            {
                return candidate;
            }
        }
    }

    private static int Mod97(string value)
    {
        var remainder = 0;
        foreach (var c in value)
        {
            var number = char.IsLetter(c) ? char.ToUpperInvariant(c) - 'A' + 10 : c - '0';
            remainder = number >= 10
                ? (remainder * 100 + number) % 97
                : (remainder * 10 + number) % 97;
        }

        return remainder;
    }
}
