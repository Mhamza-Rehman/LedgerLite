using System.Diagnostics;
using LedgerLite.Core;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace LedgerLite.Tests;

public class DatabaseTests
{
    private static readonly string Db = new ConfigurationBuilder()
        .AddUserSecrets("f7bc329e-edc1-4dcb-a5a5-e77c515e5c43")
        .Build().GetConnectionString("Ledger")!;

    private readonly PostgresWallet _wallet = new(Db);

    [Fact]
    public void Transfers_keep_money_safe()
    {
        var ids = Enumerable.Range(0, 10).Select(_ => Guid.NewGuid()).ToArray();
        foreach (var id in ids) _wallet.Handle(new Deposit(Guid.NewGuid(), id, 1000));

        var threads = Enumerable.Range(0, 50).Select(_ => new Thread(() =>
        {
            for (var i = 0; i < 200; i++)
                _wallet.Handle(new Transfer(Guid.NewGuid(),
                    ids[Random.Shared.Next(10)], ids[Random.Shared.Next(10)],
                    Random.Shared.Next(1, 500)));
        })).ToList();
        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        Assert.Equal(10_000, ids.Sum(_wallet.GetBalance));
        Assert.All(ids, id => Assert.True(_wallet.GetBalance(id) >= 0));
    }

    [Fact]
    public void Rebuild_and_read_are_fast()
    {
        var id = Guid.NewGuid();
        using (var conn = new NpgsqlConnection(Db))
        {
            conn.Open();
            using var cmd = new NpgsqlCommand(@"
                INSERT INTO events (request_id, type, to_id, amount, occurred_at)
                SELECT gen_random_uuid(), 'MoneyDeposited', @id, 1, now()
                FROM generate_series(1, 100000);
                DROP TABLE balances;", conn);
            cmd.Parameters.AddWithValue("id", id);
            cmd.ExecuteNonQuery();
        }

        var timer = Stopwatch.StartNew();
        _wallet.Rebuild();
        Assert.True(timer.Elapsed.TotalSeconds < 30);

        _wallet.GetBalance(id); // warm up
        timer.Restart();
        var balance = _wallet.GetBalance(id);
        Assert.True(timer.Elapsed.TotalMilliseconds < 20);
        Assert.Equal(100_000, balance);
    }


        [Fact]
    public void Same_request_sent_50_times_runs_once()
    {
        var command = new Deposit(Guid.NewGuid(), Guid.NewGuid(), 500);
        var results = new Result[50];

        var threads = Enumerable.Range(0, 50)
            .Select(i => new Thread(() => results[i] = _wallet.Handle(command)))
            .ToList();
        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        Assert.Equal(1, results.Count(r => r == Result.Done));
        Assert.Equal(500, _wallet.GetBalance(command.AccountId));
    }
}