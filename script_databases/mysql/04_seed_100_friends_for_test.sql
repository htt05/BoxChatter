-- ============================================================================
-- BoxChatter - Seed 100 Users & Accepted Friendships for Testing (MySQL 8.0+)
-- Target UserId: 01a21be4-5d68-76ab-a961-bb4b86ba34a4
-- Idempotent: Safe to re-run without duplicate key errors.
-- ============================================================================
USE `BoxChatterDb`;

DROP PROCEDURE IF EXISTS `sp_seed_100_friends_for_test`;

DELIMITER $$

CREATE PROCEDURE `sp_seed_100_friends_for_test`()
BEGIN
    DECLARE v_target_user_id CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci DEFAULT '01a21be4-5d68-76ab-a961-bb4b86ba34a4';
    DECLARE v_default_password_hash VARCHAR(255) DEFAULT '$2a$11$dHMReThD./Z7WIzrk.RkV.cf2oz9SJVnArJZg285eRw7yMoJaC/Ya';
    DECLARE v_now DATETIME(6) DEFAULT UTC_TIMESTAMP(6);
    DECLARE v_target_exists INT DEFAULT 0;
    DECLARE v_index INT DEFAULT 1;
    DECLARE v_suffix VARCHAR(3);
    DECLARE v_username VARCHAR(50);
    DECLARE v_email VARCHAR(100);
    DECLARE v_full_name VARCHAR(100);
    DECLARE v_bio VARCHAR(500);
    DECLARE v_is_online TINYINT(1);
    DECLARE v_last_seen DATETIME(6);
    DECLARE v_created_at DATETIME(6);
    DECLARE v_seed_user_id CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci;
    DECLARE v_requester_id CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci;
    DECLARE v_addressee_id CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci;
    DECLARE v_friendship_time DATETIME(6);
    DECLARE v_friendship_exists INT DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        RESIGNAL;
    END;

    SELECT COUNT(*) INTO v_target_exists
    FROM `Users`
    WHERE `Id` = v_target_user_id AND `IsDeleted` = 0;

    IF v_target_exists = 0 THEN
        SIGNAL SQLSTATE '45000'
            SET MESSAGE_TEXT = 'Target user 01a21be4-5d68-76ab-a961-bb4b86ba34a4 does not exist or is deleted.';
    END IF;

    START TRANSACTION;

    WHILE v_index <= 100 DO
        SET v_suffix = LPAD(CAST(v_index AS CHAR), 3, '0');
        SET v_username = CONCAT('seed_friend_', v_suffix);
        SET v_email = CONCAT('seed_friend_', v_suffix, '@boxchatter.local');
        SET v_full_name = CONCAT('Bạn Bè Test ', v_suffix);
        SET v_bio = CONCAT('Tài khoản test #', v_suffix, ' (Phase 2 Friend Graph)');
        SET v_is_online = IF(MOD(v_index, 3) = 0, 1, 0);
        SET v_last_seen = DATE_SUB(v_now, INTERVAL (v_index * 5) MINUTE);
        SET v_created_at = DATE_SUB(v_now, INTERVAL v_index DAY);
        SET v_seed_user_id = NULL;

        SELECT `Id` INTO v_seed_user_id
        FROM `Users`
        WHERE `Username` = v_username
        LIMIT 1;

        IF v_seed_user_id IS NULL THEN
            SET v_seed_user_id = UUID();

            INSERT INTO `Users`
            (
                `Id`,
                `Username`,
                `Email`,
                `PasswordHash`,
                `FullName`,
                `AvatarUrl`,
                `CoverUrl`,
                `Bio`,
                `IsOnline`,
                `IsBot`,
                `LastSeen`,
                `IsDeleted`,
                `DeletedAt`,
                `CreatedAt`,
                `AvatarPublicId`,
                `CoverPublicId`
            )
            VALUES
            (
                v_seed_user_id,
                v_username,
                v_email,
                v_default_password_hash,
                v_full_name,
                NULL,
                NULL,
                v_bio,
                v_is_online,
                0,
                v_last_seen,
                0,
                NULL,
                v_created_at,
                NULL,
                NULL
            );
        ELSE
            UPDATE `Users`
            SET `FullName` = v_full_name,
                `Bio` = v_bio
            WHERE `Id` = v_seed_user_id;
        END IF;

        SELECT COUNT(*) INTO v_friendship_exists
        FROM `Friendships`
        WHERE (`RequesterId` = v_target_user_id AND `AddresseeId` = v_seed_user_id)
           OR (`RequesterId` = v_seed_user_id AND `AddresseeId` = v_target_user_id);

        IF v_friendship_exists = 0 THEN
            SET v_requester_id = IF(MOD(v_index, 2) = 0, v_target_user_id, v_seed_user_id);
            SET v_addressee_id = IF(MOD(v_index, 2) = 0, v_seed_user_id, v_target_user_id);
            SET v_friendship_time = DATE_SUB(v_now, INTERVAL v_index HOUR);

            INSERT INTO `Friendships`
            (
                `Id`,
                `RequesterId`,
                `AddresseeId`,
                `Status`,
                `CreatedAt`,
                `UpdatedAt`
            )
            VALUES
            (
                UUID(),
                v_requester_id,
                v_addressee_id,
                1,
                v_friendship_time,
                v_friendship_time
            );
        END IF;

        SET v_index = v_index + 1;
    END WHILE;

    COMMIT;

    SELECT COUNT(*) AS `TotalAcceptedFriendsForTarget`
    FROM `Friendships`
    WHERE `Status` = 1
      AND (`RequesterId` = v_target_user_id OR `AddresseeId` = v_target_user_id);
END$$

DELIMITER ;

CALL `sp_seed_100_friends_for_test`();
DROP PROCEDURE IF EXISTS `sp_seed_100_friends_for_test`;
