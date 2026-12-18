using Banking.Accounts.Domain.Common;
using FluentValidation;

namespace Banking.Accounts.Application.Common;

internal static class ValidationExtensions
{
    public static IRuleBuilderOptions<T, decimal> ValidAmount<T>(this IRuleBuilder<T, decimal> rule) =>
        rule
            .GreaterThan(0)
            .Must(AmountRules.HasValidScale)
            .WithMessage($"'{{PropertyName}}' must not have more than {AmountRules.MaxDecimals} decimal places.");
}
