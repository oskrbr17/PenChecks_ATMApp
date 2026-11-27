using Atm.Domain;

namespace Atm.Tests;

public class AccountTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Account NewAccount(decimal balance = 100m) => new("a", "Alpha", balance);

    [Fact]
    public void Deposit_IncreasesBalance_AndRecordsTransaction()
    {
        var account = NewAccount();

        var tx = account.Deposit(25.50m, Now);

        Assert.Equal(125.50m, account.Balance);
        Assert.Equal(TransactionType.Deposit, tx.Type);
        Assert.Equal(125.50m, tx.BalanceAfter);
        Assert.Single(account.Transactions);
    }

    [Fact]
    public void Withdraw_DecreasesBalance()
    {
        var account = NewAccount();

        account.Withdraw(40m, Now);

        Assert.Equal(60m, account.Balance);
    }

    [Fact]
    public void Withdraw_ExactBalance_IsAllowed()
    {
        var account = NewAccount();

        account.Withdraw(100m, Now);

        Assert.Equal(0m, account.Balance);
    }

    [Fact]
    public void Withdraw_MoreThanBalance_Throws_AndLeavesStateUntouched()
    {
        var account = NewAccount();

        Assert.Throws<InsufficientFundsException>(() => account.Withdraw(100.01m, Now));

        Assert.Equal(100m, account.Balance);
        Assert.Empty(account.Transactions);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(1.001)]
    [InlineData(1_000_000.01)]
    public void InvalidAmounts_AreRejected(double raw)
    {
        var amount = (decimal)raw;
        var account = NewAccount();

        Assert.Throws<InvalidAmountException>(() => account.Deposit(amount, Now));
        Assert.Throws<InvalidAmountException>(() => account.Withdraw(amount, Now));
        Assert.Equal(100m, account.Balance);
    }

    [Fact]
    public void TransferOut_ToSelf_Throws()
    {
        var account = NewAccount();

        Assert.Throws<SameAccountTransferException>(() =>
            account.TransferOut(10m, account, Now, Guid.NewGuid()));
    }

    [Fact]
    public void Ledger_AssignsConsecutiveSequenceNumbers()
    {
        var account = NewAccount();

        account.Deposit(10m, Now);
        account.Withdraw(5m, Now);
        account.Deposit(1m, Now);

        Assert.Equal(new[] { 1, 2, 3 }, account.Transactions.Select(t => t.Sequence));
    }
}
