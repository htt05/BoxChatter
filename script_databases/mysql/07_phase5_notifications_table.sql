-- ============================================================================
-- BoxChatter - Phase 5: Real-time Notifications & UX Polish (MySQL 8.0+)
-- Matches EF Core configuration: NotificationConfiguration
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Table: Notifications
CREATE TABLE IF NOT EXISTS `Notifications`
(
    `Id`                   CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `RecipientId`          CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `ActorId`              CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Type`                 INT         NOT NULL,
    `ReferenceId`          CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `SecondaryReferenceId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    `IsRead`               TINYINT(1)  NOT NULL DEFAULT 0,
    `CreatedAt`            DATETIME(6) NOT NULL,

    CONSTRAINT `PK_Notifications` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Notifications_Users_ActorId` FOREIGN KEY (`ActorId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Notifications_Users_RecipientId` FOREIGN KEY (`RecipientId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notifications' AND INDEX_NAME = 'IX_Notifications_ActorId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Notifications_ActorId` ON `Notifications` (`ActorId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notifications' AND INDEX_NAME = 'IX_Notifications_RecipientId_IsRead_CreatedAt_Id'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Notifications_RecipientId_IsRead_CreatedAt_Id` ON `Notifications` (`RecipientId` ASC, `IsRead` ASC, `CreatedAt` DESC, `Id` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
