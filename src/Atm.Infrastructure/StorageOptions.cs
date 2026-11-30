using Atm.Domain;

namespace Atm.Infrastructure;

public sealed class StorageOptions
{
    public string Provider { get; set; } = "InMemory";

    public string ConnectionString { get; set; } = "Data Source=atm.db";

    public List<SeedAccount> SeedAccounts { get; set; } = [];
}

public sealed class SeedAccount
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Balance { get; set; }

    // lower-cased so both providers resolve ids the same way
    public Account ToAccount() => new(Id.Trim().ToLowerInvariant(), Name, Balance);
}
