-- ============================================================================
-- BoxChatter - Phase 2: Friendships & User Media Public IDs
-- Matches EF Core migration: AddFriendshipsAndMediaPublicIds
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Extend dbo.Users with AvatarPublicId and CoverPublicId
IF COL_LENGTH(N'dbo.Users', N'AvatarPublicId') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD AvatarPublicId NVARCHAR(255) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Users', N'CoverPublicId') IS NULL
BEGIN
    ALTER TABLE dbo.Users ADD CoverPublicId NVARCHAR(255) NULL;
END;
GO

-- 2. Table: dbo.Friendships
IF OBJECT_ID(N'dbo.Friendships', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Friendships
    (
        Id          UNIQUEIDENTIFIER NOT NULL,
        RequesterId UNIQUEIDENTIFIER NOT NULL,
        AddresseeId UNIQUEIDENTIFIER NOT NULL,
        PairUser1Id AS (CASE WHEN RequesterId < AddresseeId THEN RequesterId ELSE AddresseeId END) PERSISTED,
        PairUser2Id AS (CASE WHEN RequesterId < AddresseeId THEN AddresseeId ELSE RequesterId END) PERSISTED,
        Status      INT              NOT NULL,
        CreatedAt   DATETIME2        NOT NULL CONSTRAINT DF_Friendships_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt   DATETIME2        NOT NULL CONSTRAINT DF_Friendships_UpdatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_Friendships PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_Friendships_NoSelfFriendship CHECK (RequesterId <> AddresseeId),
        CONSTRAINT FK_Friendships_Users_RequesterId FOREIGN KEY (RequesterId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Friendships_Users_AddresseeId FOREIGN KEY (AddresseeId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Friendships_RequesterId_AddresseeId' AND object_id = OBJECT_ID(N'dbo.Friendships')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Friendships_RequesterId_AddresseeId
        ON dbo.Friendships (RequesterId, AddresseeId);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Friendships_UserPair_Unique' AND object_id = OBJECT_ID(N'dbo.Friendships')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Friendships_UserPair_Unique
        ON dbo.Friendships (PairUser1Id, PairUser2Id);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Friendships_AddresseeId_Status' AND object_id = OBJECT_ID(N'dbo.Friendships')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Friendships_AddresseeId_Status
        ON dbo.Friendships (AddresseeId, Status);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Friendships_RequesterId_Status' AND object_id = OBJECT_ID(N'dbo.Friendships')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Friendships_RequesterId_Status
        ON dbo.Friendships (RequesterId, Status);
END;
GO
