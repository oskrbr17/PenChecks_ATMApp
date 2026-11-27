namespace Atm.Domain;

public enum TransactionType
{
    Deposit,
    Withdrawal,
    TransferIn,
    TransferOut
}

/// <summary>
/// An immutable ledger entry. <see cref="BalanceAfter"/> makes history self-auditing and
/// <see cref="Sequence"/> (1-based, per account) gives a deterministic order even when two
/// entries share a timestamp. Entries sharing a <see cref="TransferId"/> are the two legs of one transfer.
/// </summary>
public sealed record Transaction(
    Guid Id,
    string AccountId,
    int Sequence,
    TransactionType Type,
    decimal Amount,
    decimal BalanceAfter,
    DateTimeOffset Timestamp,
    string Description,
    Guid? TransferId = null);
