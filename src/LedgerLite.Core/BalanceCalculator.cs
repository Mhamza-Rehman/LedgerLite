namespace LedgerLite.Core;

public static class BalanceCalculator
{
    public static long Calculate(Guid accountId, IEnumerable<WalletEvent> events)
    {
        long balance = 0;

        foreach (var e in events)
        {
            switch (e)
            {
                case MoneyDeposited d when d.AccountId == accountId:
                    balance += d.Amount;
                    break;
                case MoneyWithdrawn w when w.AccountId == accountId:
                    balance -= w.Amount;
                    break;
                case MoneyTransferred t when t.FromId == accountId:
                    balance -= t.Amount;
                    break;
                case MoneyTransferred t when t.ToId == accountId:
                    balance += t.Amount;
                    break;
            }
        }

        return balance;
    }
}