-- ============================================================================
-- BoxChatter - Phase 4.2: Message Reply (ReplyToMessageId) (MySQL 8.0+ / TiDB)
-- Matches EF Core migration: AddMessageReplyToMessageId
-- Idempotent: Safe to re-run without duplicate column/index/FK errors.
-- ============================================================================
USE `BoxChatterDb`;

SET @col_exists = (
    SELECT COUNT(1)
    FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Messages'
      AND COLUMN_NAME = 'ReplyToMessageId'
);
SET @sql_col = IF(
    @col_exists = 0,
    'ALTER TABLE `Messages` ADD COLUMN `ReplyToMessageId` CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NULL',
    'SELECT 1'
);
PREPARE stmt_col FROM @sql_col;
EXECUTE stmt_col;
DEALLOCATE PREPARE stmt_col;

SET @idx_exists = (
    SELECT COUNT(1)
    FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Messages'
      AND INDEX_NAME = 'IX_Messages_ReplyToMessageId'
);
SET @sql_idx = IF(
    @idx_exists = 0,
    'CREATE INDEX `IX_Messages_ReplyToMessageId` ON `Messages` (`ReplyToMessageId` ASC)',
    'SELECT 1'
);
PREPARE stmt_idx FROM @sql_idx;
EXECUTE stmt_idx;
DEALLOCATE PREPARE stmt_idx;

SET @fk_exists = (
    SELECT COUNT(1)
    FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Messages'
      AND CONSTRAINT_NAME = 'FK_Messages_Messages_ReplyToMessageId'
      AND CONSTRAINT_TYPE = 'FOREIGN KEY'
);
SET @sql_fk = IF(
    @fk_exists = 0,
    'ALTER TABLE `Messages` ADD CONSTRAINT `FK_Messages_Messages_ReplyToMessageId` FOREIGN KEY (`ReplyToMessageId`) REFERENCES `Messages` (`Id`) ON DELETE SET NULL',
    'SELECT 1'
);
PREPARE stmt_fk FROM @sql_fk;
EXECUTE stmt_fk;
DEALLOCATE PREPARE stmt_fk;
