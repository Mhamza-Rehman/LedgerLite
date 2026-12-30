using LedgerLite.Core;

namespace LedgerLite.Tests;

public class BalanceTests
{
    [Fact]
    public void Balance_is_calculated_from_history()
    {
        var ali = Guid.NewGuid();
        var sara = Guid.NewGuid();

        var events = new List<WalletEvent>
        {
            new MoneyDeposited(Guid.NewGuid(), DateTime.UtcNow, ali, 1000),
            new MoneyTransferred(Guid.NewGuid(), DateTime.UtcNow, ali, sara, 300),
            new MoneyWithdrawn(Guid.NewGuid(), DateTime.UtcNow, sara, 200)
        };

        Assert.Equal(700, BalanceCalculator.Calculate(ali, events));
        Assert.Equal(100, BalanceCalculator.Calculate(sara, events));
    }
}