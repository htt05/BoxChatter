-- ============================================================================
-- BoxChatter - Phase 5: Real-time Notifications & UX Polish
-- Matches EF Core migration: AddNotificationsTable
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Table: dbo.Notifications
IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        Id                   UNIQUEIDENTIFIER NOT NULL,
        RecipientId          UNIQUEIDENTIFIER NOT NULL,
        ActorId              UNIQUEIDENTIFIER NOT NULL,
        Type                 INT              NOT NULL,
        ReferenceId          UNIQUEIDENTIFIER NOT NULL,
        SecondaryReferenceId UNIQUEIDENTIFIER NULL,
        IsRead               BIT              NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT (0),
        CreatedAt            DATETIME2        NOT NULL,

        CONSTRAINT PK_Notifications PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Notifications_Users_ActorId FOREIGN KEY (ActorId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Notifications_Users_RecipientId FOREIGN KEY (RecipientId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Notifications_ActorId' AND object_id = OBJECT_ID(N'dbo.Notifications')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Notifications_ActorId
        ON dbo.Notifications (ActorId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Notifications_RecipientId_IsRead_CreatedAt_Id' AND object_id = OBJECT_ID(N'dbo.Notifications')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Notifications_RecipientId_IsRead_CreatedAt_Id
        ON dbo.Notifications (RecipientId ASC, IsRead ASC, CreatedAt DESC, Id DESC);
END;
GO
