using Atm.Domain;

namespace Atm.Application;

/// <summary>Read models. Immutable snapshots so callers never hold references to live domain objects.</summary>
public sealed record AccountSummary(string Id, string Name, decimal Balance)
{
    public static AccountSummary From(Account a) => new(a.Id, a.Name, a.Balance);
}

public sealed record TransactionSummary(
    Guid Id,
    string AccountId,
    string Type,
    decimal Amount,
    decimal BalanceAfter,
    DateTimeOffset Timestamp,
    string Description)
{
    public static TransactionSummary From(Transaction t) =>
        new(t.Id, t.AccountId, t.Type.ToString(), t.Amount, t.BalanceAfter, t.Timestamp, t.Description);
}

public sealed record TransferResult(AccountSummary From, AccountSummary To, decimal Amount);
