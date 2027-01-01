# LedgerLite
A digital wallet API in C# using Event Sourcing with CQRS. Amounts are in rupees.

## Requirements
Users can deposit, withdraw, transfer and check balances.

| Check | Condition | Target |
|---|---|---|
| Money safety | 50 threads, 10,000 transfers | Total unchanged, no negatives |
| Balance read | 100,000 stored transactions | Under 20 ms |
| Rebuild | Balance table deleted | Under 30 s |

## Setup
1. Install .NET 10 and PostgreSQL.
2. Create a database `ledgerlite` and run `database/schema.sql`.
3. `dotnet user-secrets set "ConnectionStrings:Ledger" "Host=localhost;Port=5432;Database=ledgerlite;Username=postgres;Password=YOUR_PASSWORD" --project src/LedgerLite.Api`

## Run
`dotnet run --project src/LedgerLite.Api`, then open `/swagger`.

## Test
`dotnet test`