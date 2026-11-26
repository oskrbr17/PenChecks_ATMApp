namespace Atm.Domain;

public enum TransactionType
{
    Deposit,
    Withdrawal,
    TransferIn,
    TransferOut
}

/// <summary>An immutable ledger entry. <see cref="BalanceAfter"/> makes history self-auditing.</summary>
public sealed record Transaction(
    Guid Id,
    string AccountId,
    TransactionType Type,
    decimal Amount,
    decimal BalanceAfter,
    DateTimeOffset Timestamp,
    string Description,
    Guid? TransferId = null);
