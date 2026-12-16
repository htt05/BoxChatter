-- ============================================================================
-- BoxChatter - Phase 8: Web Push Subscriptions (MySQL 8.0+)
-- Matches EF Core migration: AddUserPushSubscriptions
-- ============================================================================
USE `BoxChatterDb`;

CREATE TABLE IF NOT EXISTS `UserPushSubscriptions`
(
    `Id`           CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `UserId`       CHAR(36) CHARACTER SET ascii COLLATE ascii_bin NOT NULL,
    `Endpoint`     VARCHAR(1024) NOT NULL,
    `EndpointHash` VARCHAR(64)   NOT NULL,
    `P256dh`       VARCHAR(256)  NOT NULL,
    `Auth`         VARCHAR(128)  NOT NULL,
    `UserAgent`    VARCHAR(256)  NULL,
    `CreatedAt`    DATETIME(6)   NOT NULL,
    `UpdatedAt`    DATETIME(6)   NOT NULL,
    `LastUsedAt`   DATETIME(6)   NULL,

    CONSTRAINT `PK_UserPushSubscriptions` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_UserPushSubscriptions_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'UserPushSubscriptions'
      AND INDEX_NAME = 'IX_UserPushSubscriptions_EndpointHash'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_UserPushSubscriptions_EndpointHash` ON `UserPushSubscriptions` (`EndpointHash` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'UserPushSubscriptions'
      AND INDEX_NAME = 'IX_UserPushSubscriptions_UserId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_UserPushSubscriptions_UserId` ON `UserPushSubscriptions` (`UserId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
