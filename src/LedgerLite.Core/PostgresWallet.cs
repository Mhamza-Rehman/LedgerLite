using Npgsql;

namespace LedgerLite.Core;

public class PostgresWallet(string connectionString)
{
    private readonly NpgsqlDataSource _db = NpgsqlDataSource.Create(
    new NpgsqlConnectionStringBuilder(connectionString) { MaxPoolSize = 20 }.ConnectionString);

    public Result Handle(WalletCommand command)
    {
        using var conn = _db.OpenConnection();
        using var tx = conn.BeginTransaction(); // all or nothing
        Sql(conn, "SELECT pg_advisory_xact_lock(1)").ExecuteNonQuery(); // one writer at a time

        var seen = Sql(conn, "SELECT 1 FROM events WHERE request_id = @r", ("r", command.RequestId));
        if (seen.ExecuteScalar() is not null) return Result.Duplicate;

        var e = command.ToEvent(new DbBalances(conn));
        if (e is null) return Result.Rejected;

        (Guid? from, Guid? to, long amount) = e switch
        {
            MoneyDeposited d => ((Guid?)null, (Guid?)d.AccountId, d.Amount),
            MoneyWithdrawn w => (w.AccountId, null, w.Amount),
            MoneyTransferred t => (t.FromId, t.ToId, t.Amount),
            _ => throw new InvalidOperationException("Unknown event")
        };

        Sql(conn, @"INSERT INTO events (request_id, type, from_id, to_id, amount, occurred_at)
                    VALUES (@r, @type, @from, @to, @amount, @at)",
            ("r", e.RequestId), ("type", e.GetType().Name), ("from", from),
            ("to", to), ("amount", amount), ("at", e.OccurredAt)).ExecuteNonQuery();

        IEventObserver observer = new DbProjection(conn);
        observer.On(e);

        tx.Commit();
        return Result.Done;
    }

    public long GetBalance(Guid id)
    {
        using var conn = _db.OpenConnection();
        return new DbBalances(conn).Get(id);
    }

    public void Rebuild()
    {
        using var conn = _db.OpenConnection();
        using var tx = conn.BeginTransaction();
        Sql(conn, @"
            SELECT pg_advisory_xact_lock(1);
            CREATE TABLE IF NOT EXISTS balances (
                account_id UUID PRIMARY KEY,
                balance BIGINT NOT NULL CHECK (balance >= 0));
            TRUNCATE balances;
            INSERT INTO balances
            SELECT id, SUM(change) FROM (
                SELECT to_id AS id, amount AS change FROM events WHERE to_id IS NOT NULL
                UNION ALL
                SELECT from_id, -amount FROM events WHERE from_id IS NOT NULL
            ) x GROUP BY id;").ExecuteNonQuery();
        tx.Commit();
    }

    internal static void Change(NpgsqlConnection conn, Guid id, long amount)
    {
        Sql(conn, "INSERT INTO balances VALUES (@id, 0) ON CONFLICT DO NOTHING",
            ("id", id)).ExecuteNonQuery();
        Sql(conn, "UPDATE balances SET balance = balance + @a WHERE account_id = @id",
            ("id", id), ("a", amount)).ExecuteNonQuery();
    }

    internal static NpgsqlCommand Sql(NpgsqlConnection conn, string sql,
        params (string Name, object? Value)[] args)
    {
        var cmd = new NpgsqlCommand(sql, conn);
        foreach (var (name, value) in args)
            cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }
}

internal class DbBalances(NpgsqlConnection conn) : IBalances
{
    public long Get(Guid id) =>
        PostgresWallet.Sql(conn, "SELECT balance FROM balances WHERE account_id = @id", ("id", id))
            .ExecuteScalar() as long? ?? 0;
}


internal class DbProjection(NpgsqlConnection conn) : IEventObserver
{
    public void On(WalletEvent e)
    {
        switch (e)
        {
            case MoneyDeposited d: PostgresWallet.Change(conn, d.AccountId, d.Amount); break;
            case MoneyWithdrawn w: PostgresWallet.Change(conn, w.AccountId, -w.Amount); break;
            case MoneyTransferred t:
                PostgresWallet.Change(conn, t.FromId, -t.Amount);
                PostgresWallet.Change(conn, t.ToId, t.Amount);
                break;
        }
    }
}