 -- ============================================================================
-- BoxChatter - Phase 4.2: Message Reply (ReplyToMessageId)
-- Compatible with MySQL 8+ / TiDB Cloud (Pomelo EF Core parity)
-- ============================================================================
-- BoxChatter - Phase 4.2: Message Reply (ReplyToMessageId) (SQL Server)
-- Idempotent: Safe to re-run without duplicate column/index/FK errors.
-- ============================================================================
USE [BoxChatter];
GO

SET @db_name = DATABASE();
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

SET @col_exists = (
    SELECT COUNT(*)
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = @db_name
      AND TABLE_NAME = 'Messages'
      AND COLUMN_NAME = 'ReplyToMessageId'
);
SET @sql_col = IF(
    @col_exists = 0,
    'ALTER TABLE `Messages` ADD COLUMN `ReplyToMessageId` char(36) COLLATE ascii_bin NULL;',
    'SELECT 1;'
);
PREPARE stmt_col FROM @sql_col;
EXECUTE stmt_col;
DEALLOCATE PREPARE stmt_col;
IF COL_LENGTH(N'dbo.Messages', N'ReplyToMessageId') IS NULL
BEGIN
    ALTER TABLE dbo.Messages
        ADD ReplyToMessageId UNIQUEIDENTIFIER NULL;
END;
GO

SET @idx_exists = (
    SELECT COUNT(*)
    FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = @db_name
      AND TABLE_NAME = 'Messages'
      AND INDEX_NAME = 'IX_Messages_ReplyToMessageId'
);
SET @sql_idx = IF(
    @idx_exists = 0,
    'CREATE INDEX `IX_Messages_ReplyToMessageId` ON `Messages` (`ReplyToMessageId`);',
    'SELECT 1;'
);
PREPARE stmt_idx FROM @sql_idx;
EXECUTE stmt_idx;
DEALLOCATE PREPARE stmt_idx;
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

SET @fk_exists = (
    SELECT COUNT(*)
    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = @db_name
      AND TABLE_NAME = 'Messages'
      AND CONSTRAINT_NAME = 'FK_Messages_Messages_ReplyToMessageId'
      AND CONSTRAINT_TYPE = 'FOREIGN KEY'
);
SET @sql_fk = IF(
    @fk_exists = 0,
    'ALTER TABLE `Messages` ADD CONSTRAINT `FK_Messages_Messages_ReplyToMessageId` FOREIGN KEY (`ReplyToMessageId`) REFERENCES `Messages` (`Id`) ON DELETE SET NULL;',
    'SELECT 1;'
);
PREPARE stmt_fk FROM @sql_fk;
EXECUTE stmt_fk;
DEALLOCATE PREPARE stmt_fk;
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
