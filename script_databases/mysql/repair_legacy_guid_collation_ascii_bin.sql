-- ============================================================================
-- BoxChatter - One-Time Repair Script (MySQL 8.0+ / 9.x / TiDB)
-- Converts legacy CHAR(36) GUID columns (e.g. ascii_general_ci created before
-- commit 1101df7 "config ascii_bin") to CHARACTER SET ascii COLLATE ascii_bin
-- to match AppDbContext (UseGuidCollation("ascii_bin")) and all EF migrations.
--
-- DO NOT run on a brand-new DB created from scripts 01..12 (already ascii_bin).
-- Safe/idempotent to re-run on an existing DB.
-- Back up BoxChatterDb before running on production data.
-- ============================================================================
USE `BoxChatterDb`;

DELIMITER $$

DROP PROCEDURE IF EXISTS `sp_boxchatter_drop_fk_if_exists`$$
CREATE PROCEDURE `sp_boxchatter_drop_fk_if_exists`(IN p_table VARCHAR(64), IN p_fk VARCHAR(64))
BEGIN
    IF EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = p_table
          AND CONSTRAINT_NAME = p_fk
          AND CONSTRAINT_TYPE = 'FOREIGN KEY'
    ) THEN
        SET @ddl = CONCAT('ALTER TABLE `', p_table, '` DROP FOREIGN KEY `', p_fk, '`');
        PREPARE stmt FROM @ddl;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
    END IF;
END$$

DROP PROCEDURE IF EXISTS `sp_boxchatter_add_fk_if_exists`$$
CREATE PROCEDURE `sp_boxchatter_add_fk_if_exists`(
    IN p_table VARCHAR(64),
    IN p_fk VARCHAR(64),
    IN p_col VARCHAR(64),
    IN p_ref_table VARCHAR(64),
    IN p_ref_col VARCHAR(64),
    IN p_on_delete VARCHAR(20)
)
BEGIN
    IF EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLES
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_table
    ) AND EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLES
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_ref_table
    ) AND EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = p_table AND COLUMN_NAME = p_col
    ) AND NOT EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS
        WHERE CONSTRAINT_SCHEMA = DATABASE()
          AND TABLE_NAME = p_table
          AND CONSTRAINT_NAME = p_fk
          AND CONSTRAINT_TYPE = 'FOREIGN KEY'
    ) THEN
        SET @ddl = CONCAT(
            'ALTER TABLE `', p_table, '` ADD CONSTRAINT `', p_fk,
            '` FOREIGN KEY (`', p_col, '`) REFERENCES `', p_ref_table,
            '` (`', p_ref_col, '`) ON DELETE ', p_on_delete
        );
        PREPARE stmt FROM @ddl;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
    END IF;
END$$

DROP PROCEDURE IF EXISTS `sp_boxchatter_modify_guid_col`$$
CREATE PROCEDURE `sp_boxchatter_modify_guid_col`(
    IN p_table VARCHAR(64),
    IN p_col VARCHAR(64),
    IN p_nullability VARCHAR(10)
)
BEGIN
    IF EXISTS (
        SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_SCHEMA = DATABASE()
          AND TABLE_NAME = p_table
          AND COLUMN_NAME = p_col
          AND (CHARACTER_SET_NAME <> 'ascii' OR COLLATION_NAME <> 'ascii_bin' OR CHARACTER_SET_NAME IS NULL)
    ) THEN
        SET @ddl = CONCAT(
            'ALTER TABLE `', p_table, '` MODIFY COLUMN `', p_col,
            '` CHAR(36) CHARACTER SET ascii COLLATE ascii_bin ', p_nullability
        );
        PREPARE stmt FROM @ddl;
        EXECUTE stmt;
        DEALLOCATE PREPARE stmt;
    END IF;
END$$

DELIMITER ;

-- 1. Drop foreign keys referencing/using GUID columns (only if they exist)
CALL `sp_boxchatter_drop_fk_if_exists`('RefreshTokens', 'FK_RefreshTokens_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('Friendships', 'FK_Friendships_Users_RequesterId');
CALL `sp_boxchatter_drop_fk_if_exists`('Friendships', 'FK_Friendships_Users_AddresseeId');
CALL `sp_boxchatter_drop_fk_if_exists`('Posts', 'FK_Posts_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('PostMedia', 'FK_PostMedia_Posts_PostId');
CALL `sp_boxchatter_drop_fk_if_exists`('PostLikes', 'FK_PostLikes_Posts_PostId');
CALL `sp_boxchatter_drop_fk_if_exists`('PostLikes', 'FK_PostLikes_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('Comments', 'FK_Comments_Posts_PostId');
CALL `sp_boxchatter_drop_fk_if_exists`('Comments', 'FK_Comments_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('Comments', 'FK_Comments_Comments_ParentCommentId');
CALL `sp_boxchatter_drop_fk_if_exists`('Messages', 'FK_Messages_Conversations_ConversationId');
CALL `sp_boxchatter_drop_fk_if_exists`('Messages', 'FK_Messages_Users_SenderId');
CALL `sp_boxchatter_drop_fk_if_exists`('Messages', 'FK_Messages_Messages_ReplyToMessageId');
CALL `sp_boxchatter_drop_fk_if_exists`('Messages', 'FK_Messages_Calls_CallId');
CALL `sp_boxchatter_drop_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Conversations_ConversationId');
CALL `sp_boxchatter_drop_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Messages_LastReadMessageId');
CALL `sp_boxchatter_drop_fk_if_exists`('Conversations', 'FK_Conversations_Messages_LastMessageId');
CALL `sp_boxchatter_drop_fk_if_exists`('Notifications', 'FK_Notifications_Users_ActorId');
CALL `sp_boxchatter_drop_fk_if_exists`('Notifications', 'FK_Notifications_Users_RecipientId');
CALL `sp_boxchatter_drop_fk_if_exists`('UserPushSubscriptions', 'FK_UserPushSubscriptions_Users_UserId');
CALL `sp_boxchatter_drop_fk_if_exists`('Calls', 'FK_Calls_Conversations_ConversationId');
CALL `sp_boxchatter_drop_fk_if_exists`('Calls', 'FK_Calls_Users_CallerId');
CALL `sp_boxchatter_drop_fk_if_exists`('Calls', 'FK_Calls_Users_CalleeId');

-- 2. Drop Friendships generated columns + index before altering RequesterId/AddresseeId
--    (MySQL ERROR 3108 forbids modifying a column referenced by a generated column.)
SET @needs_friend_gen = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Friendships'
      AND COLUMN_NAME IN ('RequesterId', 'AddresseeId', 'PairUser1Id', 'PairUser2Id')
      AND (CHARACTER_SET_NAME <> 'ascii' OR COLLATION_NAME <> 'ascii_bin' OR CHARACTER_SET_NAME IS NULL)
);
SET @has_pair_idx = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Friendships'
      AND INDEX_NAME = 'IX_Friendships_UserPair_Unique'
);
SET @sql = IF(@needs_friend_gen > 0 AND @has_pair_idx > 0,
    'DROP INDEX `IX_Friendships_UserPair_Unique` ON `Friendships`',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @has_pair_cols = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Friendships'
      AND COLUMN_NAME IN ('PairUser1Id', 'PairUser2Id')
);
SET @sql = IF(@needs_friend_gen > 0 AND @has_pair_cols = 2,
    'ALTER TABLE `Friendships` DROP COLUMN `PairUser1Id`, DROP COLUMN `PairUser2Id`',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 3. Convert every GUID column to CHAR(36) CHARACTER SET ascii COLLATE ascii_bin
CALL `sp_boxchatter_modify_guid_col`('Users', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('RefreshTokens', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('RefreshTokens', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Friendships', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Friendships', 'RequesterId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Friendships', 'AddresseeId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Posts', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Posts', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('PostMedia', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('PostMedia', 'PostId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('PostLikes', 'PostId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('PostLikes', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Comments', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Comments', 'PostId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Comments', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Comments', 'ParentCommentId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('Conversations', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Conversations', 'LastMessageId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('Messages', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Messages', 'ConversationId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Messages', 'SenderId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Messages', 'ReplyToMessageId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('Messages', 'CallId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('ConversationParticipants', 'ConversationId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('ConversationParticipants', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('ConversationParticipants', 'LastReadMessageId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('Notifications', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Notifications', 'RecipientId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Notifications', 'ActorId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Notifications', 'ReferenceId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Notifications', 'SecondaryReferenceId', 'NULL');
CALL `sp_boxchatter_modify_guid_col`('UserPushSubscriptions', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('UserPushSubscriptions', 'UserId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Calls', 'Id', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Calls', 'ConversationId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Calls', 'CallerId', 'NOT NULL');
CALL `sp_boxchatter_modify_guid_col`('Calls', 'CalleeId', 'NOT NULL');

-- Recreate Friendships generated columns with ascii_bin if dropped
SET @has_pair_cols_after = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.COLUMNS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Friendships'
      AND COLUMN_NAME IN ('PairUser1Id', 'PairUser2Id')
);
SET @has_friendships = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Friendships'
);
SET @sql = IF(@has_friendships > 0 AND @has_pair_cols_after = 0,
    'ALTER TABLE `Friendships`
        ADD COLUMN `PairUser1Id` CHAR(36) CHARACTER SET ascii COLLATE ascii_bin
            GENERATED ALWAYS AS (CASE WHEN `RequesterId` < `AddresseeId` THEN `RequesterId` ELSE `AddresseeId` END) STORED,
        ADD COLUMN `PairUser2Id` CHAR(36) CHARACTER SET ascii COLLATE ascii_bin
            GENERATED ALWAYS AS (CASE WHEN `RequesterId` < `AddresseeId` THEN `AddresseeId` ELSE `RequesterId` END) STORED',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @has_pair_idx = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE()
      AND TABLE_NAME = 'Friendships'
      AND INDEX_NAME = 'IX_Friendships_UserPair_Unique'
);
SET @sql = IF(@has_friendships > 0 AND @has_pair_idx = 0,
    'CREATE UNIQUE INDEX `IX_Friendships_UserPair_Unique` ON `Friendships` (`PairUser1Id`, `PairUser2Id`)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 4. Recreate all foreign keys with exact EF Core names and ON DELETE rules
CALL `sp_boxchatter_add_fk_if_exists`('RefreshTokens', 'FK_RefreshTokens_Users_UserId', 'UserId', 'Users', 'Id', 'CASCADE');
CALL `sp_boxchatter_add_fk_if_exists`('Friendships', 'FK_Friendships_Users_RequesterId', 'RequesterId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Friendships', 'FK_Friendships_Users_AddresseeId', 'AddresseeId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Posts', 'FK_Posts_Users_UserId', 'UserId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('PostMedia', 'FK_PostMedia_Posts_PostId', 'PostId', 'Posts', 'Id', 'CASCADE');
CALL `sp_boxchatter_add_fk_if_exists`('PostLikes', 'FK_PostLikes_Posts_PostId', 'PostId', 'Posts', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('PostLikes', 'FK_PostLikes_Users_UserId', 'UserId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Comments', 'FK_Comments_Posts_PostId', 'PostId', 'Posts', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Comments', 'FK_Comments_Users_UserId', 'UserId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Comments', 'FK_Comments_Comments_ParentCommentId', 'ParentCommentId', 'Comments', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Messages', 'FK_Messages_Conversations_ConversationId', 'ConversationId', 'Conversations', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Messages', 'FK_Messages_Users_SenderId', 'SenderId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Messages', 'FK_Messages_Messages_ReplyToMessageId', 'ReplyToMessageId', 'Messages', 'Id', 'SET NULL');
CALL `sp_boxchatter_add_fk_if_exists`('Messages', 'FK_Messages_Calls_CallId', 'CallId', 'Calls', 'Id', 'SET NULL');
CALL `sp_boxchatter_add_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Conversations_ConversationId', 'ConversationId', 'Conversations', 'Id', 'CASCADE');
CALL `sp_boxchatter_add_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Users_UserId', 'UserId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('ConversationParticipants', 'FK_ConversationParticipants_Messages_LastReadMessageId', 'LastReadMessageId', 'Messages', 'Id', 'NO ACTION');
CALL `sp_boxchatter_add_fk_if_exists`('Conversations', 'FK_Conversations_Messages_LastMessageId', 'LastMessageId', 'Messages', 'Id', 'NO ACTION');
CALL `sp_boxchatter_add_fk_if_exists`('Notifications', 'FK_Notifications_Users_ActorId', 'ActorId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Notifications', 'FK_Notifications_Users_RecipientId', 'RecipientId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('UserPushSubscriptions', 'FK_UserPushSubscriptions_Users_UserId', 'UserId', 'Users', 'Id', 'CASCADE');
CALL `sp_boxchatter_add_fk_if_exists`('Calls', 'FK_Calls_Conversations_ConversationId', 'ConversationId', 'Conversations', 'Id', 'CASCADE');
CALL `sp_boxchatter_add_fk_if_exists`('Calls', 'FK_Calls_Users_CallerId', 'CallerId', 'Users', 'Id', 'RESTRICT');
CALL `sp_boxchatter_add_fk_if_exists`('Calls', 'FK_Calls_Users_CalleeId', 'CalleeId', 'Users', 'Id', 'RESTRICT');

-- 5. Clean up temporary procedures
DROP PROCEDURE IF EXISTS `sp_boxchatter_drop_fk_if_exists`;
DROP PROCEDURE IF EXISTS `sp_boxchatter_add_fk_if_exists`;
DROP PROCEDURE IF EXISTS `sp_boxchatter_modify_guid_col`;
