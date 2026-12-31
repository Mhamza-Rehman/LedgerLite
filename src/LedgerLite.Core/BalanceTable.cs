using System.Collections.Concurrent;

namespace LedgerLite.Core;

public interface IEventObserver
{
    void On(WalletEvent e);
}

public interface IBalances { long Get(Guid id); }
public class BalanceTable : IEventObserver, IBalances
{
    private readonly ConcurrentDictionary<Guid, long> _balances = new();

    public long Get(Guid id) => _balances.GetValueOrDefault(id);

    public void On(WalletEvent e)
    {
        switch (e)
        {
            case MoneyDeposited d: Add(d.AccountId, d.Amount); break;
            case MoneyWithdrawn w: Add(w.AccountId, -w.Amount); break;
            case MoneyTransferred t: Add(t.FromId, -t.Amount); Add(t.ToId, t.Amount); break;
        }
    }

    private void Add(Guid id, long amount) =>
        _balances.AddOrUpdate(id, amount, (_, old) => old + amount);
}