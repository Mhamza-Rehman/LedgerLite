

# LedgerLite — Architecture Diagrams

This document contains three architecture diagrams showing the LedgerLite system at different levels of detail.

## 1. System Context Diagram

This diagram shows LedgerLite as a complete system and how an external client interacts with it.

```mermaid
flowchart TD
    Client["User / API Client"]
    LedgerLite["LedgerLite Wallet API"]

    Client -->|"Deposit, Withdraw, Transfer"| LedgerLite
    Client -->|"Check Balance"| LedgerLite
    Client -->|"Manually Trigger Rebuild"| LedgerLite
```

**Explanation:**

- The User or API Client sends HTTP requests.
- LedgerLite exposes wallet operations through its Web API.
- The client can deposit, withdraw, transfer money, check balances, and manually trigger balance rebuilding.
- Swagger UI can be used as an API client during development and testing.

## 2. Container Diagram

This diagram shows the main technical parts of LedgerLite and how they communicate.

```mermaid
flowchart TD
    Client["User / API Client"]

    subgraph Application["LedgerLite Application"]
        API["ASP.NET Core Web API"]
        Controller["WalletController"]
        Wallet["PostgresWallet"]
        
        API --> Controller
        Controller --> Wallet
    end

    subgraph Database["PostgreSQL Database"]
        Events[("events table")]
        Balances[("balances table")]
    end

    Client -->|"HTTP Requests"| API
    Wallet -->|"Store and Read Events"| Events
    Wallet -->|"Read and Update Balances"| Balances
```

**Explanation:**

- ASP.NET Core Web API receives HTTP requests.
- `WalletController` handles API endpoints and forwards wallet operations.
- `PostgresWallet` contains the main wallet processing and database logic.
- PostgreSQL stores permanent transaction history in the `events` table.
- The `balances` table stores current account balances for fast reads.

Both tables belong to the same PostgreSQL database.

## 3. Component Diagram

This diagram shows the internal components involved in processing wallet operations.

```mermaid
flowchart TD
    Client["API Client"]
    Controller["WalletController"]
    Wallet["PostgresWallet"]

    subgraph Commands["Command Components"]
        Deposit["Deposit"]
        Withdraw["Withdraw"]
        Transfer["Transfer"]
    end

    subgraph Processing["Wallet Processing"]
        DbBalances["DbBalances"]
        Events["WalletEvent Types"]
        Projection["DbProjection"]
    end

    subgraph Database["PostgreSQL"]
        EventTable[("events")]
        BalanceTable[("balances")]
    end

    Client -->|"HTTP Request"| Controller
    Controller -->|"Handle(command)"| Wallet

    Wallet -->|"Validate command"| Deposit
    Wallet -->|"Validate command"| Withdraw
    Wallet -->|"Validate command"| Transfer

    Deposit -->|"Creates event"| Events
    Withdraw -->|"Creates event"| Events
    Transfer -->|"Creates event"| Events

    Wallet -->|"Read current balance"| DbBalances
    DbBalances -->|"SELECT"| BalanceTable

    Wallet -->|"Insert event"| EventTable
    Wallet -->|"On(event)"| Projection
    Projection -->|"Update affected accounts"| BalanceTable

    Wallet -->|"Rebuild from event history"| EventTable
    Wallet -->|"Reconstruct balances"| BalanceTable
```

**Explanation:**

- `WalletController` receives the request and calls `PostgresWallet`.
- The appropriate command validates the requested operation and creates an event if valid.
- `DbBalances` reads the current balance from PostgreSQL.
- `PostgresWallet` inserts the new event into the `events` table.
- `DbProjection` implements `IEventObserver` and updates the affected balances.
- During rebuilding, `PostgresWallet` reconstructs the balances table from the stored event history.

The event insertion and balance update happen within the same database transaction.

---

