-- ============================================================================
-- BoxChatter - Phase 9: 1-1 Voice Call (SQL Server)
-- Matches EF Core migration: AddVoiceCallsAndCallMessages
-- Idempotent: Safe to re-run without duplicate table/column/index/FK errors.
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Calls', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Calls
    (
        Id              UNIQUEIDENTIFIER NOT NULL,
        ConversationId  UNIQUEIDENTIFIER NOT NULL,
        CallerId        UNIQUEIDENTIFIER NOT NULL,
        CalleeId        UNIQUEIDENTIFIER NOT NULL,
        Status          INT              NOT NULL,
        EndReason       INT              NOT NULL,
        StartedAt       DATETIME2        NOT NULL,
        AnsweredAt      DATETIME2        NULL,
        EndedAt         DATETIME2        NULL,
        DurationSeconds INT              NOT NULL CONSTRAINT DF_Calls_DurationSeconds DEFAULT 0,
        CreatedAt       DATETIME2        NOT NULL,

        CONSTRAINT PK_Calls PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Calls_Conversations_ConversationId FOREIGN KEY (ConversationId)
            REFERENCES dbo.Conversations (Id)
            ON DELETE CASCADE,
        CONSTRAINT FK_Calls_Users_CallerId FOREIGN KEY (CallerId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Calls_Users_CalleeId FOREIGN KEY (CalleeId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Calls_ConversationId_StartedAt'
      AND object_id = OBJECT_ID(N'dbo.Calls')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Calls_ConversationId_StartedAt
        ON dbo.Calls (ConversationId ASC, StartedAt DESC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Calls_CallerId'
      AND object_id = OBJECT_ID(N'dbo.Calls')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Calls_CallerId
        ON dbo.Calls (CallerId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Calls_CalleeId'
      AND object_id = OBJECT_ID(N'dbo.Calls')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Calls_CalleeId
        ON dbo.Calls (CalleeId ASC);
END;
GO

IF COL_LENGTH(N'dbo.Messages', N'CallId') IS NULL
BEGIN
    ALTER TABLE dbo.Messages
        ADD CallId UNIQUEIDENTIFIER NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Messages_CallId'
      AND object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_CallId
        ON dbo.Messages (CallId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE name = N'FK_Messages_Calls_CallId'
      AND parent_object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    ALTER TABLE dbo.Messages
        ADD CONSTRAINT FK_Messages_Calls_CallId
            FOREIGN KEY (CallId)
            REFERENCES dbo.Calls (Id)
            ON DELETE NO ACTION;
END;
GO
