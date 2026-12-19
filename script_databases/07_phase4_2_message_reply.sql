-- ============================================================================
-- BoxChatter - Phase 4.2: Message Reply (ReplyToMessageId) (SQL Server)
-- Matches EF Core migration: AddMessageReplyToMessageId
-- Idempotent: Safe to re-run without duplicate column/index/FK errors.
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Messages', N'ReplyToMessageId') IS NULL
BEGIN
    ALTER TABLE dbo.Messages
        ADD ReplyToMessageId UNIQUEIDENTIFIER NULL;
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE name = N'IX_Messages_ReplyToMessageId'
      AND object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_ReplyToMessageId
        ON dbo.Messages (ReplyToMessageId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Messages_Messages_ReplyToMessageId'
      AND parent_object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    -- SQL Server forbids ON DELETE SET NULL on self-referencing tables when multiple cascade paths exist.
    ALTER TABLE dbo.Messages
        ADD CONSTRAINT FK_Messages_Messages_ReplyToMessageId
            FOREIGN KEY (ReplyToMessageId)
            REFERENCES dbo.Messages (Id)
            ON DELETE NO ACTION;
END;
GO
