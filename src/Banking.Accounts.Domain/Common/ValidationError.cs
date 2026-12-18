namespace Banking.Accounts.Domain.Common;

/// <summary>
/// Validation failure carrying per-field messages, e.g. { "Amount": ["Must be greater than 0."] }.
/// </summary>
public sealed record ValidationError(IReadOnlyDictionary<string, string[]> Errors)
    : Error("Validation.General", "One or more validation errors occurred.", ErrorType.Validation);
