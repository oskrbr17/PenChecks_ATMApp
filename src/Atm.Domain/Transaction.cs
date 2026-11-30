namespace Atm.Domain;

public enum TransactionType
{
    Deposit,
    Withdrawal,
    TransferIn,
    TransferOut
}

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
