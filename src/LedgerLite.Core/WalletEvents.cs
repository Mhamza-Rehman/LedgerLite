namespace LedgerLite.Core;

public abstract record WalletEvent(Guid RequestId, DateTime OccurredAt);

public record MoneyDeposited(Guid RequestId, DateTime OccurredAt, Guid AccountId, long Amount)
    : WalletEvent(RequestId, OccurredAt);

public record MoneyWithdrawn(Guid RequestId, DateTime OccurredAt, Guid AccountId, long Amount)
    : WalletEvent(RequestId, OccurredAt);

public record MoneyTransferred(Guid RequestId, DateTime OccurredAt, Guid FromId, Guid ToId, long Amount)
    : WalletEvent(RequestId, OccurredAt);