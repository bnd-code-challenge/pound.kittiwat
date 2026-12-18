namespace Banking.Accounts.Infrastructure.Persistence;

public enum DatabaseProvider
{
    InMemory,
    SqlServer,
}

/// <summary>
/// Bound from the "Database" configuration section.
/// Connection strings come from "ConnectionStrings:Primary" and "ConnectionStrings:Replica"
/// (in Azure Key Vault: secrets "ConnectionStrings--Primary" and "ConnectionStrings--Replica").
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public DatabaseProvider Provider { get; init; } = DatabaseProvider.InMemory;

    public string InMemoryDatabaseName { get; init; } = "Banking";
}
