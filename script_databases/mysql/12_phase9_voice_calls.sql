-- ============================================================================
-- BoxChatter - Phase 9: 1-1 Voice Call (MySQL 8.0+ / TiDB)
-- Matches EF Core migration: AddVoiceCallsAndCallMessages
-- Idempotent: Safe to re-run without duplicate table/column/index/FK errors.
-- ============================================================================
USE `BoxChatterDb`;

CREATE TABLE IF NOT EXISTS `Calls`
(
    `Id`              CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `ConversationId`  CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `CallerId`        CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `CalleeId`        CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `Status`          INT         NOT NULL,
    `EndReason`       INT         NOT NULL,
    `StartedAt`       DATETIME(6) NOT NULL,
    `AnsweredAt`      DATETIME(6) NULL,
    `EndedAt`         DATETIME(6) NULL,
    `DurationSeconds` INT         NOT NULL DEFAULT 0,
    `CreatedAt`       DATETIME(6) NOT NULL,

    CONSTRAINT `PK_Calls` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Calls_Conversations_ConversationId` FOREIGN KEY (`ConversationId`)
        REFERENCES `Conversations` (`Id`)
        ON DELETE CASCADE,
    CONSTRAINT `FK_Calls_Users_CallerId` FOREIGN KEY (`CallerId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Calls_Users_CalleeId` FOREIGN KEY (`CalleeId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Calls' AND INDEX_NAME = 'IX_Calls_ConversationId_StartedAt'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Calls_ConversationId_StartedAt` ON `Calls` (`ConversationId` ASC, `StartedAt` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Calls' AND INDEX_NAME = 'IX_Calls_CallerId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Calls_CallerId` ON `Calls` (`CallerId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Calls' AND INDEX_NAME = 'IX_Calls_CalleeId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Calls_CalleeId` ON `Calls` (`CalleeId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Messages' AND COLUMN_NAME = 'CallId'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Messages` ADD COLUMN `CallId` CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Messages' AND INDEX_NAME = 'IX_Messages_CallId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Messages_CallId` ON `Messages` (`CallId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @fk_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = DATABASE() AND TABLE_NAME = 'Messages' AND CONSTRAINT_NAME = 'FK_Messages_Calls_CallId' AND CONSTRAINT_TYPE = 'FOREIGN KEY'
);
SET @sql = IF(@fk_exists = 0,
    'ALTER TABLE `Messages` ADD CONSTRAINT `FK_Messages_Calls_CallId` FOREIGN KEY (`CallId`) REFERENCES `Calls` (`Id`) ON DELETE SET NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
