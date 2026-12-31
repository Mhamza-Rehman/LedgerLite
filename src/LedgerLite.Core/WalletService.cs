namespace LedgerLite.Core;

public enum Result { Done, Duplicate, Rejected }

public class WalletService
{
    private readonly object _gate = new();
    private readonly List<WalletEvent> _history = new();
    private readonly HashSet<Guid> _processed = new();

    public BalanceTable Balances { get; } = new();

    public Result Handle(WalletCommand command)
    {
        lock (_gate) // only one change at a time
        {
            if (_processed.Contains(command.RequestId)) return Result.Duplicate;

            var e = command.ToEvent(Balances);
            if (e is null) return Result.Rejected;

            _history.Add(e);
            _processed.Add(e.RequestId);
            Balances.On(e);
            return Result.Done;
        }
    }
}