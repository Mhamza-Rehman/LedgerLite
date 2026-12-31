using LedgerLite.Core;

namespace LedgerLite.Tests;

public class WalletTests
{
    [Fact]
    public void Resent_request_runs_once()
    {
        var wallet = new WalletService();
        var command = new Deposit(Guid.NewGuid(), Guid.NewGuid(), 500);

        Assert.Equal(Result.Done, wallet.Handle(command));
        Assert.Equal(Result.Duplicate, wallet.Handle(command));
        Assert.Equal(500, wallet.Balances.Get(command.AccountId));
    }

    [Fact]
    public void Stress_test_keeps_money_safe()
    {
        var wallet = new WalletService();
        var ids = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids) wallet.Handle(new Deposit(Guid.NewGuid(), id, 1000));

        var threads = Enumerable.Range(0, 50).Select(_ => new Thread(() =>
        {
            for (var i = 0; i < 200; i++) // 50 x 200 = 10,000 transfers
                wallet.Handle(new Transfer(Guid.NewGuid(),
                    ids[Random.Shared.Next(10)], ids[Random.Shared.Next(10)],
                    Random.Shared.Next(1, 500)));
        })).ToList();

        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        Assert.Equal(10_000, ids.Sum(id => wallet.Balances.Get(id)));
        Assert.All(ids, id => Assert.True(wallet.Balances.Get(id) >= 0));
    }
}