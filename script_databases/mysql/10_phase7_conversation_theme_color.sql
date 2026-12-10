-- ============================================================================
-- BoxChatter - Shared Conversation Theme Color (MySQL 8.0+)
-- ============================================================================
USE `BoxChatterDb`;

SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Conversations' AND COLUMN_NAME = 'ThemeColor'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Conversations` ADD COLUMN `ThemeColor` VARCHAR(16) NULL',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
