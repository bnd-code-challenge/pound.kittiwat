-- Banking database schema (database-first).
-- Run on the PRIMARY database. Replicas receive it through replication.
-- After changing this file, re-run it and re-scaffold (see readme).

IF SCHEMA_ID(N'accounts') IS NULL EXEC(N'CREATE SCHEMA [accounts]');
GO

CREATE TABLE [accounts].[Customers] (
    [Id]           uniqueidentifier NOT NULL,
    [FirstName]    nvarchar(100)    NOT NULL,
    [LastName]     nvarchar(100)    NOT NULL,
    [CreatedAtUtc] datetime2        NOT NULL,
    CONSTRAINT [PK_Customers] PRIMARY KEY ([Id])
);

CREATE TABLE [accounts].[Accounts] (
    [Id]           uniqueidentifier NOT NULL,
    [CustomerId]   uniqueidentifier NOT NULL,
    [Iban]         varchar(34)      NOT NULL,
    [Currency]     char(3)          NOT NULL,
    [Balance]      decimal(19,4)    NOT NULL,
    [CreatedAtUtc] datetime2        NOT NULL,
    [RowVersion]   rowversion       NOT NULL,
    CONSTRAINT [PK_Accounts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Accounts_Customers_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [accounts].[Customers] ([Id])
);
CREATE INDEX [IX_Accounts_CustomerId] ON [accounts].[Accounts] ([CustomerId]);
CREATE UNIQUE INDEX [IX_Accounts_Iban] ON [accounts].[Accounts] ([Iban]);

-- Append-only ledger.
CREATE TABLE [accounts].[Transactions] (
    [Id]                    uniqueidentifier NOT NULL,
    [AccountId]             uniqueidentifier NOT NULL,
    [Type]                  varchar(20)      NOT NULL, -- Deposit | TransferOut | TransferIn
    [Amount]                decimal(19,4)    NOT NULL,
    [Fee]                   decimal(19,4)    NOT NULL,
    [NetAmount]             decimal(19,4)    NOT NULL,
    [BalanceAfter]          decimal(19,4)    NOT NULL,
    [TransferId]            uniqueidentifier NULL,
    [CounterpartyAccountId] uniqueidentifier NULL,
    [CreatedAtUtc]          datetime2        NOT NULL,
    CONSTRAINT [PK_Transactions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Transactions_Accounts_AccountId] FOREIGN KEY ([AccountId]) REFERENCES [accounts].[Accounts] ([Id])
);
CREATE INDEX [IX_Transactions_AccountId_CreatedAtUtc] ON [accounts].[Transactions] ([AccountId], [CreatedAtUtc]);
CREATE INDEX [IX_Transactions_TransferId] ON [accounts].[Transactions] ([TransferId]);

-- Fee rate per transaction type (0.001 = 0.1%). Editable by admin later.
CREATE TABLE [accounts].[FeeSettings] (
    [TransactionType] varchar(20)  NOT NULL, -- Deposit | Transfer
    [Rate]            decimal(9,6) NOT NULL,
    [UpdatedAtUtc]    datetime2    NOT NULL,
    CONSTRAINT [PK_FeeSettings] PRIMARY KEY ([TransactionType])
);

INSERT INTO [accounts].[FeeSettings] ([TransactionType], [Rate], [UpdatedAtUtc])
VALUES ('Deposit', 0.001, SYSUTCDATETIME()),
       ('Transfer', 0.001, SYSUTCDATETIME());
GO
