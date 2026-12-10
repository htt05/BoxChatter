-- ============================================================================
-- BoxChatter - RSS Feed Sync Support (Posts external source columns + Bot User)
-- Matches EF Core migration: AddRssFeedSyncFields
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Seed fixed BoxChatter News RSS system user
IF NOT EXISTS (
    SELECT 1 FROM dbo.Users
    WHERE Id = '01900000-0000-7000-8000-000000000002'
       OR Username = N'boxchatter_news'
)
BEGIN
    INSERT INTO dbo.Users
    (
        Id,
        Username,
        Email,
        PasswordHash,
        FullName,
        AvatarUrl,
        Bio,
        IsOnline,
        IsBot,
        IsDeleted,
        CreatedAt
    )
    VALUES
    (
        '01900000-0000-7000-8000-000000000002',
        N'boxchatter_news',
        N'news@boxchatter.local',
        N'!BOT_ACCOUNT_LOGIN_DISABLED!',
        N'BoxChatter News',
        NULL,
        N'Tổng hợp tin tức công nghệ và đời sống mới nhất trên bảng tin BoxChatter.',
        1,
        1,
        0,
        SYSUTCDATETIME()
    );
END;
GO

-- 2. Add external source columns to dbo.Posts
IF COL_LENGTH(N'dbo.Posts', N'ExternalSource') IS NULL
BEGIN
    ALTER TABLE dbo.Posts ADD ExternalSource NVARCHAR(32) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Posts', N'ExternalSourceName') IS NULL
BEGIN
    ALTER TABLE dbo.Posts ADD ExternalSourceName NVARCHAR(100) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Posts', N'ExternalPostId') IS NULL
BEGIN
    ALTER TABLE dbo.Posts ADD ExternalPostId NVARCHAR(256) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Posts', N'ExternalUrl') IS NULL
BEGIN
    ALTER TABLE dbo.Posts ADD ExternalUrl NVARCHAR(500) NULL;
END;
GO

-- 3. Update IX_Posts_IsDeleted_CreatedAt_Id to include ExternalSource
IF EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Posts_IsDeleted_CreatedAt_Id'
      AND object_id = OBJECT_ID(N'dbo.Posts')
)
BEGIN
    DROP INDEX IX_Posts_IsDeleted_CreatedAt_Id ON dbo.Posts;
END;
GO

CREATE NONCLUSTERED INDEX IX_Posts_IsDeleted_CreatedAt_Id
ON dbo.Posts (IsDeleted ASC, CreatedAt DESC, Id DESC)
INCLUDE (UserId, Privacy, ExternalSource);
GO

-- 4. Create unique filtered index for deduplicating synced external posts
IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Posts_ExternalSource_ExternalPostId'
      AND object_id = OBJECT_ID(N'dbo.Posts')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Posts_ExternalSource_ExternalPostId
    ON dbo.Posts (ExternalSource ASC, ExternalPostId ASC)
    WHERE ExternalSource IS NOT NULL AND ExternalPostId IS NOT NULL;
END;
GO
