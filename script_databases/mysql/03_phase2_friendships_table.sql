-- ============================================================================
-- BoxChatter - Phase 2: Friendships & User Media Public IDs (MySQL 8.0+)
-- Matches EF Core configuration: FriendshipConfiguration & UserConfiguration
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Extend Users with AvatarPublicId and CoverPublicId
SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'AvatarPublicId'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Users` ADD COLUMN `AvatarPublicId` VARCHAR(255) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'CoverPublicId'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Users` ADD COLUMN `CoverPublicId` VARCHAR(255) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 2. Table: Friendships
CREATE TABLE IF NOT EXISTS `Friendships`
(
    `Id`          CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `RequesterId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `AddresseeId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `PairUser1Id` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci
        GENERATED ALWAYS AS (CASE WHEN `RequesterId` < `AddresseeId` THEN `RequesterId` ELSE `AddresseeId` END) STORED,
    `PairUser2Id` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci
        GENERATED ALWAYS AS (CASE WHEN `RequesterId` < `AddresseeId` THEN `AddresseeId` ELSE `RequesterId` END) STORED,
    `Status`      INT         NOT NULL,
    `CreatedAt`   DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    `UpdatedAt`   DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),

    CONSTRAINT `PK_Friendships` PRIMARY KEY (`Id`),
    CONSTRAINT `CK_Friendships_NoSelfFriendship` CHECK (`RequesterId` <> `AddresseeId`),
    CONSTRAINT `FK_Friendships_Users_RequesterId` FOREIGN KEY (`RequesterId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Friendships_Users_AddresseeId` FOREIGN KEY (`AddresseeId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Friendships' AND INDEX_NAME = 'IX_Friendships_RequesterId_AddresseeId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_Friendships_RequesterId_AddresseeId` ON `Friendships` (`RequesterId`, `AddresseeId`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Friendships' AND INDEX_NAME = 'IX_Friendships_UserPair_Unique'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_Friendships_UserPair_Unique` ON `Friendships` (`PairUser1Id`, `PairUser2Id`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Friendships' AND INDEX_NAME = 'IX_Friendships_AddresseeId_Status'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Friendships_AddresseeId_Status` ON `Friendships` (`AddresseeId`, `Status`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Friendships' AND INDEX_NAME = 'IX_Friendships_RequesterId_Status'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Friendships_RequesterId_Status` ON `Friendships` (`RequesterId`, `Status`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
