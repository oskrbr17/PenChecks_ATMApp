namespace Atm.Domain;

/// <summary>
/// Aggregate root. All balance mutations go through this class so the invariants
/// (positive amounts, no overdraft, every change recorded in the ledger) cannot be bypassed.
/// Not thread-safe by itself: callers serialise access (see AtmService).
/// </summary>
public sealed class Account
{
    public const decimal MaxAmount = 1_000_000m;

    private readonly List<Transaction> _transactions = [];

    public Account(string id, string name, decimal openingBalance = 0m)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (openingBalance < 0)
            throw new ArgumentOutOfRangeException(nameof(openingBalance), "Opening balance cannot be negative.");

        Id = id;
        Name = name;
        Balance = openingBalance;
    }

    // Required by EF Core to materialise the aggregate; never used by application code.
    private Account()
    {
        Id = null!;
        Name = null!;
    }

    public string Id { get; }
    public string Name { get; }
    public decimal Balance { get; private set; }
    public IReadOnlyList<Transaction> Transactions => _transactions;

    public Transaction Deposit(decimal amount, DateTimeOffset at) =>
        Credit(TransactionType.Deposit, amount, at, "Deposit", transferId: null);

    public Transaction Withdraw(decimal amount, DateTimeOffset at) =>
        Debit(TransactionType.Withdrawal, amount, at, "Withdrawal", transferId: null);

    public Transaction TransferOut(decimal amount, Account destination, DateTimeOffset at, Guid transferId)
    {
        if (ReferenceEquals(this, destination) || Id == destination.Id)
            throw new SameAccountTransferException();

        return Debit(TransactionType.TransferOut, amount, at, $"Transfer to {destination.Name}", transferId);
    }

    public Transaction TransferIn(decimal amount, Account source, DateTimeOffset at, Guid transferId) =>
        Credit(TransactionType.TransferIn, amount, at, $"Transfer from {source.Name}", transferId);

    private Transaction Credit(TransactionType type, decimal amount, DateTimeOffset at, string description, Guid? transferId)
    {
        ValidateAmount(amount);
        if (Balance + amount > decimal.MaxValue / 2)
            throw new InvalidAmountException("Resulting balance is too large.");

        Balance += amount;
        return Record(type, amount, at, description, transferId);
    }

    private Transaction Debit(TransactionType type, decimal amount, DateTimeOffset at, string description, Guid? transferId)
    {
        ValidateAmount(amount);
        if (amount > Balance)
            throw new InsufficientFundsException(Balance, amount);

        Balance -= amount;
        return Record(type, amount, at, description, transferId);
    }

    private Transaction Record(TransactionType type, decimal amount, DateTimeOffset at, string description, Guid? transferId)
    {
        var tx = new Transaction(
            Guid.NewGuid(), Id, _transactions.Count + 1, type, amount, Balance, at, description, transferId);
        _transactions.Add(tx);
        return tx;
    }

    private static void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
            throw new InvalidAmountException("Amount must be greater than zero.");
        if (decimal.Round(amount, 2) != amount)
            throw new InvalidAmountException("Amount cannot have more than two decimal places.");
        if (amount > MaxAmount)
            throw new InvalidAmountException($"Amount cannot exceed {MaxAmount:C} per transaction.");
    }
}
