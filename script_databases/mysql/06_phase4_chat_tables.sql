-- ============================================================================
-- BoxChatter - Phase 4: Real-time Engine & Chat System (MySQL 8.0+)
-- Matches EF Core configuration: Conversation, Message, ConversationParticipant
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Table: Conversations
CREATE TABLE IF NOT EXISTS `Conversations`
(
    `Id`            CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Type`          INT          NOT NULL,
    `Name`          VARCHAR(100) NULL,
    `AvatarUrl`     VARCHAR(500) NULL,
    `LastMessageId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    `UpdatedAt`     DATETIME(6)  NOT NULL,
    `CreatedAt`     DATETIME(6)  NOT NULL,

    CONSTRAINT `PK_Conversations` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Conversations' AND INDEX_NAME = 'IX_Conversations_UpdatedAt'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Conversations_UpdatedAt` ON `Conversations` (`UpdatedAt` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Conversations' AND INDEX_NAME = 'IX_Conversations_LastMessageId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Conversations_LastMessageId` ON `Conversations` (`LastMessageId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 2. Table: Messages
CREATE TABLE IF NOT EXISTS `Messages`
(
    `Id`             CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `ConversationId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `SenderId`       CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Content`        LONGTEXT     NULL,
    `MediaUrl`       VARCHAR(500) NULL,
    `MediaPublicId`  VARCHAR(255) NULL,
    `MessageType`    INT          NOT NULL,
    `IsDeleted`      TINYINT(1)   NOT NULL DEFAULT 0,
    `DeletedAt`      DATETIME(6)  NULL,
    `CreatedAt`      DATETIME(6)  NOT NULL,

    CONSTRAINT `PK_Messages` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Messages_Conversations_ConversationId` FOREIGN KEY (`ConversationId`)
        REFERENCES `Conversations` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Messages_Users_SenderId` FOREIGN KEY (`SenderId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Messages' AND INDEX_NAME = 'IX_Messages_ConversationId_CreatedAt_Id'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Messages_ConversationId_CreatedAt_Id` ON `Messages` (`ConversationId` ASC, `CreatedAt` DESC, `Id` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Messages' AND INDEX_NAME = 'IX_Messages_SenderId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Messages_SenderId` ON `Messages` (`SenderId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 3. Table: ConversationParticipants
CREATE TABLE IF NOT EXISTS `ConversationParticipants`
(
    `ConversationId`    CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `UserId`            CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Role`              INT         NOT NULL,
    `JoinedAt`          DATETIME(6) NOT NULL,
    `LastReadMessageId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    `LastReadAt`        DATETIME(6) NULL,

    CONSTRAINT `PK_ConversationParticipants` PRIMARY KEY (`ConversationId`, `UserId`),
    CONSTRAINT `FK_ConversationParticipants_Conversations_ConversationId` FOREIGN KEY (`ConversationId`)
        REFERENCES `Conversations` (`Id`)
        ON DELETE CASCADE,
    CONSTRAINT `FK_ConversationParticipants_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_ConversationParticipants_Messages_LastReadMessageId` FOREIGN KEY (`LastReadMessageId`)
        REFERENCES `Messages` (`Id`)
        ON DELETE NO ACTION
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ConversationParticipants' AND INDEX_NAME = 'IX_ConversationParticipants_UserId_ConversationId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_ConversationParticipants_UserId_ConversationId` ON `ConversationParticipants` (`UserId` ASC, `ConversationId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'ConversationParticipants' AND INDEX_NAME = 'IX_ConversationParticipants_LastReadMessageId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_ConversationParticipants_LastReadMessageId` ON `ConversationParticipants` (`LastReadMessageId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 4. Circular FK: Conversations.LastMessageId -> Messages.Id
SET @fk_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
    WHERE CONSTRAINT_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Conversations'
      AND CONSTRAINT_NAME = 'FK_Conversations_Messages_LastMessageId'
      AND CONSTRAINT_TYPE = 'FOREIGN KEY'
);
SET @sql = IF(@fk_exists = 0,
    'ALTER TABLE `Conversations` ADD CONSTRAINT `FK_Conversations_Messages_LastMessageId` FOREIGN KEY (`LastMessageId`) REFERENCES `Messages` (`Id`) ON DELETE NO ACTION',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
