-- ============================================================================
-- BoxChatter - Phase 6: AI Chatbot Support (Users.IsBot + Seed BoxChatter AI) (MySQL 8.0+)
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Add IsBot column to Users
SET @col_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'IsBot'
);
SET @sql = IF(@col_exists = 0,
    'ALTER TABLE `Users` ADD COLUMN `IsBot` TINYINT(1) NOT NULL DEFAULT 0',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 2. Seed fixed BoxChatter AI system user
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
    '01900000-0000-7000-8000-000000000001',
    'boxchatter_ai',
    'ai@boxchatter.local',
    '!BOT_ACCOUNT_LOGIN_DISABLED!',
    'BoxChatter AI',
    NULL,
    'Trợ lý AI thông minh của BoxChatter — luôn sẵn sàng hỗ trợ bạn.',
    1,
    1,
    0,
    UTC_TIMESTAMP(6)
);
