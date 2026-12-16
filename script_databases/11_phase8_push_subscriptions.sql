-- ============================================================================
-- BoxChatter - Phase 8: Web Push Subscriptions (SQL Server)
-- Matches EF Core migration: AddUserPushSubscriptions
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.UserPushSubscriptions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.UserPushSubscriptions
    (
        Id           UNIQUEIDENTIFIER NOT NULL,
        UserId       UNIQUEIDENTIFIER NOT NULL,
        Endpoint     NVARCHAR(1024)   NOT NULL,
        EndpointHash NVARCHAR(64)     NOT NULL,
        P256dh       NVARCHAR(256)    NOT NULL,
        Auth         NVARCHAR(128)    NOT NULL,
        UserAgent    NVARCHAR(256)    NULL,
        CreatedAt    DATETIME2        NOT NULL,
        UpdatedAt    DATETIME2        NOT NULL,
        LastUsedAt   DATETIME2        NULL,

        CONSTRAINT PK_UserPushSubscriptions PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_UserPushSubscriptions_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_UserPushSubscriptions_EndpointHash'
      AND object_id = OBJECT_ID(N'dbo.UserPushSubscriptions')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX IX_UserPushSubscriptions_EndpointHash
        ON dbo.UserPushSubscriptions (EndpointHash ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_UserPushSubscriptions_UserId'
      AND object_id = OBJECT_ID(N'dbo.UserPushSubscriptions')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_UserPushSubscriptions_UserId
        ON dbo.UserPushSubscriptions (UserId ASC);
END;
GO
