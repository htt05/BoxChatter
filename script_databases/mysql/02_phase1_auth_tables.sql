-- ============================================================================
-- BoxChatter - Phase 1: Authentication & Security Core Tables (MySQL 8.0+)
-- Matches EF Core entities: User & RefreshToken
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Table: Users
CREATE TABLE IF NOT EXISTS `Users`
(
    `Id`           CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Username`     VARCHAR(50)  NOT NULL,
    `Email`        VARCHAR(100) NOT NULL,
    `PasswordHash` VARCHAR(255) NOT NULL,
    `FullName`     VARCHAR(100) NOT NULL,
    `AvatarUrl`    VARCHAR(500) NULL,
    `CoverUrl`     VARCHAR(500) NULL,
    `Bio`          VARCHAR(500) NULL,
    `IsOnline`     TINYINT(1)   NOT NULL DEFAULT 0,
    `LastSeen`     DATETIME(6)  NULL,
    `IsDeleted`    TINYINT(1)   NOT NULL DEFAULT 0,
    `DeletedAt`    DATETIME(6)  NULL,
    `CreatedAt`    DATETIME(6)  NOT NULL DEFAULT (UTC_TIMESTAMP(6)),

    CONSTRAINT `PK_Users` PRIMARY KEY (`Id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND INDEX_NAME = 'IX_Users_Username'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_Users_Username` ON `Users` (`Username`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND INDEX_NAME = 'IX_Users_Email'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_Users_Email` ON `Users` (`Email`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 2. Table: RefreshTokens
CREATE TABLE IF NOT EXISTS `RefreshTokens`
(
    `Id`                  CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `UserId`              CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `TokenHash`           VARCHAR(255) NOT NULL,
    `ExpiresAt`           DATETIME(6)  NOT NULL,
    `RevokedAt`           DATETIME(6)  NULL,
    `ReplacedByTokenHash` VARCHAR(255) NULL,
    `CreatedByIp`         VARCHAR(50)  NULL,
    `CreatedAt`           DATETIME(6)  NOT NULL DEFAULT (UTC_TIMESTAMP(6)),

    CONSTRAINT `PK_RefreshTokens` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_RefreshTokens_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'RefreshTokens' AND INDEX_NAME = 'IX_RefreshTokens_TokenHash'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_RefreshTokens_TokenHash` ON `RefreshTokens` (`TokenHash`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'RefreshTokens' AND INDEX_NAME = 'IX_RefreshTokens_UserId_RevokedAt'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_RefreshTokens_UserId_RevokedAt` ON `RefreshTokens` (`UserId`, `RevokedAt`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
