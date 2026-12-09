-- ============================================================================
-- BoxChatter - Phase 3: News Feed, Media Posts, Likes & 2-Level Comments (MySQL 8.0+)
-- Matches EF Core configuration: Post, PostMedia, PostLike, Comment
-- ============================================================================
USE `BoxChatterDb`;

-- 1. Table: Posts
CREATE TABLE IF NOT EXISTS `Posts`
(
    `Id`        CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `UserId`    CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Content`   LONGTEXT    NULL,
    `Privacy`   INT         NOT NULL,
    `IsDeleted` TINYINT(1)  NOT NULL DEFAULT 0,
    `DeletedAt` DATETIME(6) NULL,
    `CreatedAt` DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    `UpdatedAt` DATETIME(6) NULL,

    CONSTRAINT `PK_Posts` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Posts_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND INDEX_NAME = 'IX_Posts_IsDeleted_CreatedAt_Id'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Posts_IsDeleted_CreatedAt_Id` ON `Posts` (`IsDeleted` ASC, `CreatedAt` DESC, `Id` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Posts' AND INDEX_NAME = 'IX_Posts_UserId_IsDeleted_CreatedAt'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Posts_UserId_IsDeleted_CreatedAt` ON `Posts` (`UserId` ASC, `IsDeleted` ASC, `CreatedAt` DESC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 2. Table: PostMedia
CREATE TABLE IF NOT EXISTS `PostMedia`
(
    `Id`        CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `PostId`    CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Url`       VARCHAR(500) NOT NULL,
    `PublicId`  VARCHAR(255) NULL,
    `MediaType` INT          NOT NULL,
    `Width`     INT          NULL,
    `Height`    INT          NULL,
    `SortOrder` INT          NOT NULL,

    CONSTRAINT `PK_PostMedia` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_PostMedia_Posts_PostId` FOREIGN KEY (`PostId`)
        REFERENCES `Posts` (`Id`)
        ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'PostMedia' AND INDEX_NAME = 'IX_PostMedia_PostId_SortOrder'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_PostMedia_PostId_SortOrder` ON `PostMedia` (`PostId` ASC, `SortOrder` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 3. Table: PostLikes
CREATE TABLE IF NOT EXISTS `PostLikes`
(
    `PostId`    CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `UserId`    CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `CreatedAt` DATETIME(6) NOT NULL DEFAULT (UTC_TIMESTAMP(6)),

    CONSTRAINT `PK_PostLikes` PRIMARY KEY (`PostId`, `UserId`),
    CONSTRAINT `FK_PostLikes_Posts_PostId` FOREIGN KEY (`PostId`)
        REFERENCES `Posts` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_PostLikes_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'PostLikes' AND INDEX_NAME = 'IX_PostLikes_UserId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_PostLikes_UserId` ON `PostLikes` (`UserId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

-- 4. Table: Comments
CREATE TABLE IF NOT EXISTS `Comments`
(
    `Id`              CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `PostId`          CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `UserId`          CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `ParentCommentId` CHAR(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    `Content`         VARCHAR(1000) NOT NULL,
    `IsDeleted`       TINYINT(1)    NOT NULL DEFAULT 0,
    `DeletedAt`       DATETIME(6)   NULL,
    `CreatedAt`       DATETIME(6)   NOT NULL DEFAULT (UTC_TIMESTAMP(6)),
    `UpdatedAt`       DATETIME(6)   NULL,

    CONSTRAINT `PK_Comments` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Comments_Posts_PostId` FOREIGN KEY (`PostId`)
        REFERENCES `Posts` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Comments_Users_UserId` FOREIGN KEY (`UserId`)
        REFERENCES `Users` (`Id`)
        ON DELETE RESTRICT,
    CONSTRAINT `FK_Comments_Comments_ParentCommentId` FOREIGN KEY (`ParentCommentId`)
        REFERENCES `Comments` (`Id`)
        ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Comments' AND INDEX_NAME = 'IX_Comments_PostId_IsDeleted_CreatedAt_Id'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Comments_PostId_IsDeleted_CreatedAt_Id` ON `Comments` (`PostId` ASC, `IsDeleted` ASC, `CreatedAt` ASC, `Id` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Comments' AND INDEX_NAME = 'IX_Comments_ParentCommentId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Comments_ParentCommentId` ON `Comments` (`ParentCommentId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;

SET @idx_exists = (
    SELECT COUNT(1) FROM INFORMATION_SCHEMA.STATISTICS
    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Comments' AND INDEX_NAME = 'IX_Comments_UserId'
);
SET @sql = IF(@idx_exists = 0,
    'CREATE INDEX `IX_Comments_UserId` ON `Comments` (`UserId` ASC)',
    'SELECT 1');
PREPARE stmt FROM @sql;
EXECUTE stmt;
DEALLOCATE PREPARE stmt;
