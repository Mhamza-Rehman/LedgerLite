CREATE TABLE IF NOT EXISTS events (
    id          BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    request_id  UUID NOT NULL UNIQUE,
    type        TEXT NOT NULL,
    from_id     UUID,
    to_id       UUID,
    amount      BIGINT NOT NULL CHECK (amount > 0),
    occurred_at TIMESTAMPTZ NOT NULL
);

CREATE TABLE IF NOT EXISTS balances (
    account_id UUID PRIMARY KEY,
    balance    BIGINT NOT NULL CHECK (balance >= 0)
);