namespace Atm.Domain;

public abstract class DomainException : Exception
{
    protected DomainException(string code, string message) : base(message) => Code = code;

    public string Code { get; }
}

public sealed class InvalidAmountException(string message)
    : DomainException("invalid_amount", message);

public sealed class InsufficientFundsException(decimal balance, decimal requested)
    : DomainException(
        "insufficient_funds",
        $"Insufficient funds: balance is {balance:C}, requested {requested:C}.");

public sealed class SameAccountTransferException()
    : DomainException("same_account", "Cannot transfer to the same account.");

public sealed class AccountNotFoundException(string accountId)
    : DomainException("account_not_found", $"Account '{accountId}' was not found.");
