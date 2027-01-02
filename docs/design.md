# LedgerLite — System Design

## 1. System Overview

LedgerLite is a digital wallet API developed using C#, .NET 10, ASP.NET Core Web API, PostgreSQL and Npgsql.

It supports the following operations:

- Deposit money
- Withdraw money
- Transfer money between accounts
- Check account balance
- Rebuild balances from stored events

The system uses Event Sourcing and a simple CQRS approach to maintain transaction history and provide efficient balance reads.

## 2. Architecture

### 2.1 Event Sourcing

LedgerLite follows the Event Sourcing approach. Instead of relying only on the current account balance, successful wallet operations are stored as permanent events in the `events` table.

The main event types are:

- `MoneyDeposited`
- `MoneyWithdrawn`
- `MoneyTransferred`

Each event contains a unique RequestId and timestamp. Transfer events contain the sender, receiver and amount in a single database row.

The `events` table acts as the historical record of successful wallet operations.

The current account balances can be reconstructed from this event history using the `Rebuild()` method.

### 2.2 Simple CQRS

LedgerLite separates write operations from balance-reading operations.

**Write side:**
- Deposit, Withdraw and Transfer commands are processed through `PostgresWallet.Handle()`.
- Valid commands produce wallet events.
- Events are inserted into the `events` table.
- `DbProjection` updates the `balances` table.

**Read side:**
- `GetBalance()` retrieves the current balance through `DbBalances`.
- It reads directly from the `balances` table rather than recalculating the complete event history.

Both tables exist in the same PostgreSQL database. The separation is based on responsibilities, not separate databases.

### 2.3 Rebuilding Balances

The `Rebuild()` method reconstructs the balances table from the stored event history.

It:
1. Acquires the PostgreSQL advisory lock.
2. Starts a database transaction.
3. Ensures the balances table exists.
4. Clears the existing balance records.
5. Calculates account balances using the stored events.
6. Commits the transaction.

This allows the system to recover its balance projection without deleting the original transaction history.

Rebuild is manually triggered through the API endpoint `POST /api/wallet/rebuild`.

## 3. Design Patterns

### 3.1 Command Pattern

The Command Pattern represents wallet requests as objects.

The base command is `WalletCommand`, with three concrete commands:

- `Deposit`
- `Withdraw`
- `Transfer`

Each command implements `ToEvent()`, which checks the relevant business rules and returns a corresponding event when valid. Invalid commands return null.

The command represents an intention to perform an operation, whereas the event represents a successful operation.

`PostgresWallet.Handle()` is responsible for processing the command and persisting the generated event.

### 3.2 Observer Pattern

LedgerLite uses an Observer-style abstraction for updating the balance projection.

- `IEventObserver` defines the observer contract through `On(WalletEvent e)`.
- `DbProjection` implements this interface.
- `DbProjection.On()` processes events and updates the affected account balances.
- `PostgresWallet.Handle()` directly creates and invokes the observer after inserting an event.

The current implementation uses one directly invoked observer. It does not maintain a collection of subscribers or implement automatic multi-observer notification.

## 4. Components and Responsibilities

| Component | Responsibility |
|---|---|
| `WalletController` | Receives HTTP requests and calls wallet operations. |
| `PostgresWallet` | Coordinates database transactions, event insertion, balance reads and rebuilding. |
| `WalletCommand` | Base type for wallet commands. |
| `Deposit`, `Withdraw`, `Transfer` | Represent wallet requests and validate business rules. |
| `WalletEvent` | Base type for wallet events. |
| `MoneyDeposited`, `MoneyWithdrawn`, `MoneyTransferred` | Represent successful wallet operations. |
| `IBalances` | Defines the balance-reading contract. |
| `DbBalances` | Reads account balances from PostgreSQL. |
| `IEventObserver` | Defines the event observer contract. |
| `DbProjection` | Updates the database balance projection after an event. |
| `BalanceCalculator` | Calculates balances from an event collection. |
| `BalanceTable` | Maintains balances in memory and implements `IBalances` and `IEventObserver`. |
| `WalletService` | Provides an in-memory wallet implementation used by in-memory tests. |

`Program.cs` configures the ASP.NET Core application and registers `PostgresWallet` as the API wallet implementation.

The `schema.sql` file defines the database tables and constraints, including unique request IDs and non-negative balances.

## 5. Concurrency and Data Integrity

`PostgresWallet.Handle()` uses a PostgreSQL transaction-level advisory lock to serialize wallet write operations.

It checks whether a RequestId has already been processed before validating and inserting a new event.

The event insertion and balance projection update occur within the same transaction. This ensures that both changes are committed together.

The database schema also enforces:
- Unique RequestIds in the events table.
- Positive event amounts.
- Non-negative account balances.

## 6. Test Responsibilities

| Test | Component Tested | Purpose |
|---|---|---|
| `Balance_is_calculated_from_history` | `BalanceCalculator` | Verifies balance calculation from events. |
| `Resent_request_runs_once` | `WalletService.Handle()` | Verifies duplicate request handling in memory. |
| `Stress_test_keeps_money_safe` | `WalletService.Handle()` | Verifies concurrent in-memory wallet operations. |
| `Transfers_keep_money_safe` | `PostgresWallet.Handle()` | Verifies database transfer safety under concurrency. |
| `Rebuild_and_read_are_fast` | `PostgresWallet.Rebuild()` and `GetBalance()` | Verifies rebuilding and balance-read performance. |

The in-memory tests verify `WalletService`, while the database tests verify the PostgreSQL implementation.

The supplied database tests do not include a separate duplicate-request test for `PostgresWallet`.

The performance test checks that rebuilding 100,000 events takes less than 30 seconds and that a warmed-up balance read takes less than 20 milliseconds in the test environment.