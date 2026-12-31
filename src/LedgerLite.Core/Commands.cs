namespace LedgerLite.Core;

// Each command checks its rules and returns an event, or null if not allowed
public abstract record WalletCommand(Guid RequestId)
{
    public abstract WalletEvent? ToEvent(IBalances balances);
}

public record Deposit(Guid RequestId, Guid AccountId, long Amount) : WalletCommand(RequestId)
{
    public override WalletEvent? ToEvent(IBalances balances) =>
        Amount > 0 ? new MoneyDeposited(RequestId, DateTime.UtcNow, AccountId, Amount) : null;
}

public record Withdraw(Guid RequestId, Guid AccountId, long Amount) : WalletCommand(RequestId)
{
    public override WalletEvent? ToEvent(IBalances balances) =>
        Amount > 0 && balances.Get(AccountId) >= Amount
            ? new MoneyWithdrawn(RequestId, DateTime.UtcNow, AccountId, Amount) : null;
}

public record Transfer(Guid RequestId, Guid FromId, Guid ToId, long Amount) : WalletCommand(RequestId)
{
    public override WalletEvent? ToEvent(IBalances balances) =>
        Amount > 0 && FromId != ToId && balances.Get(FromId) >= Amount
            ? new MoneyTransferred(RequestId, DateTime.UtcNow, FromId, ToId, Amount) : null;
}