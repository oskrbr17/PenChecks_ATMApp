using Atm.Domain;

namespace Atm.Infrastructure;

/// <summary>Bound from the <c>Atm:Storage</c> configuration section.</summary>
public sealed class StorageOptions
{
    /// <summary><c>InMemory</c> (default, lost on restart) or <c>Sqlite</c> (persistent).</summary>
    public string Provider { get; set; } = "InMemory";

    /// <summary>Only used by the Sqlite provider.</summary>
    public string ConnectionString { get; set; } = "Data Source=atm.db";

    /// <summary>Accounts created on first start when the store is empty.</summary>
    public List<SeedAccount> SeedAccounts { get; set; } = [];
}

public sealed class SeedAccount
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Balance { get; set; }

    // Ids are normalised to lower case so lookups behave the same on every provider.
    public Account ToAccount() => new(Id.Trim().ToLowerInvariant(), Name, Balance);
}
