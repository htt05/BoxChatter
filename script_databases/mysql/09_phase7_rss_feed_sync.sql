-- ============================================================================
-- BoxChatter - RSS Feed Sync Support (Posts external source columns + Bot User) (MySQL 8.0+)
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Seed fixed BoxChatter News RSS system user
INSERT IGNORE INTO `Users`
(
    `Id`,
    `Username`,
    `Email`,
    `PasswordHash`,
    `FullName`,
    `AvatarUrl`,
    `Bio`,
    `IsOnline`,
    `IsBot`,
    `IsDeleted`,
    `CreatedAt`
)
VALUES
(
    '01900000-0000-7000-8000-000000000002',
    'boxchatter_news',
    'news@boxchatter.local',
    '!BOT_ACCOUNT_LOGIN_DISABLED!',
    'BoxChatter News',
    NULL,
    'Tổng hợp tin tức công nghệ và đời sống mới nhất trên bảng tin BoxChatter.',
    1,
    1,
    0,
    UTC_TIMESTAMP(6)
);

-- 2. Add external source columns to Posts
SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND COLUMN_NAME = 'ExternalSource'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Posts` ADD COLUMN `ExternalSource` VARCHAR(32) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND COLUMN_NAME = 'ExternalSourceName'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Posts` ADD COLUMN `ExternalSourceName` VARCHAR(100) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND COLUMN_NAME = 'ExternalPostId'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Posts` ADD COLUMN `ExternalPostId` VARCHAR(256) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND COLUMN_NAME = 'ExternalUrl'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Posts` ADD COLUMN `ExternalUrl` VARCHAR(500) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 3. Create unique index for deduplicating synced external posts
-- Note: MySQL allows multiple (NULL, NULL) rows in a UNIQUE index, so normal user posts are unaffected.
SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND INDEX_NAME = 'IX_Posts_ExternalSource_ExternalPostId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE UNIQUE INDEX `IX_Posts_ExternalSource_ExternalPostId` ON `Posts` (`ExternalSource` ASC, `ExternalPostId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
