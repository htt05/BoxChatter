-- ============================================================================
-- BoxChatter - Phase 1: Authentication & Security Core Tables
-- Matches EF Core entities: User & RefreshToken
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Table: dbo.Users
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users
    (
        Id           UNIQUEIDENTIFIER NOT NULL,
        Username     NVARCHAR(50)     NOT NULL,
        Email        NVARCHAR(100)    NOT NULL,
        PasswordHash NVARCHAR(255)    NOT NULL,
        FullName     NVARCHAR(100)    NOT NULL,
        AvatarUrl    NVARCHAR(500)    NULL,
        CoverUrl     NVARCHAR(500)    NULL,
        Bio          NVARCHAR(500)    NULL,
        IsOnline     BIT              NOT NULL CONSTRAINT DF_Users_IsOnline DEFAULT (0),
        LastSeen     DATETIME2        NULL,
        IsDeleted    BIT              NOT NULL CONSTRAINT DF_Users_IsDeleted DEFAULT (0),
        DeletedAt    DATETIME2        NULL,
        CreatedAt    DATETIME2        NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_Users PRIMARY KEY CLUSTERED (Id)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Users_Username' AND object_id = OBJECT_ID(N'dbo.Users')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Users_Username
        ON dbo.Users (Username);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Users_Email' AND object_id = OBJECT_ID(N'dbo.Users')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_Users_Email
        ON dbo.Users (Email);
END;
GO

-- 2. Table: dbo.RefreshTokens
IF OBJECT_ID(N'dbo.RefreshTokens', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.RefreshTokens
    (
        Id                  UNIQUEIDENTIFIER NOT NULL,
        UserId              UNIQUEIDENTIFIER NOT NULL,
        TokenHash           NVARCHAR(255)    NOT NULL,
        ExpiresAt           DATETIME2        NOT NULL,
        RevokedAt           DATETIME2        NULL,
        ReplacedByTokenHash NVARCHAR(255)    NULL,
        CreatedByIp         NVARCHAR(50)     NULL,
        CreatedAt           DATETIME2        NOT NULL CONSTRAINT DF_RefreshTokens_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_RefreshTokens PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_RefreshTokens_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_RefreshTokens_TokenHash' AND object_id = OBJECT_ID(N'dbo.RefreshTokens')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_RefreshTokens_TokenHash
        ON dbo.RefreshTokens (TokenHash);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_RefreshTokens_UserId_RevokedAt' AND object_id = OBJECT_ID(N'dbo.RefreshTokens')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_RefreshTokens_UserId_RevokedAt
        ON dbo.RefreshTokens (UserId, RevokedAt);
END;
GO
