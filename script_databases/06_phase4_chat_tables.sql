-- ============================================================================
-- BoxChatter - Phase 4: Real-time Engine & Chat System
-- Matches EF Core migration: AddChatConversationsAndMessages
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Table: dbo.Conversations
IF OBJECT_ID(N'dbo.Conversations', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Conversations
    (
        Id            UNIQUEIDENTIFIER NOT NULL,
        Type          INT              NOT NULL,
        Name          NVARCHAR(100)    NULL,
        AvatarUrl     NVARCHAR(500)    NULL,
        LastMessageId UNIQUEIDENTIFIER NULL,
        UpdatedAt     DATETIME2        NOT NULL,
        CreatedAt     DATETIME2        NOT NULL,

        CONSTRAINT PK_Conversations PRIMARY KEY CLUSTERED (Id)
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Conversations_UpdatedAt' AND object_id = OBJECT_ID(N'dbo.Conversations')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Conversations_UpdatedAt
        ON dbo.Conversations (UpdatedAt DESC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Conversations_LastMessageId' AND object_id = OBJECT_ID(N'dbo.Conversations')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Conversations_LastMessageId
        ON dbo.Conversations (LastMessageId ASC);
END;
GO

-- 2. Table: dbo.Messages
IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Messages
    (
        Id             UNIQUEIDENTIFIER NOT NULL,
        ConversationId UNIQUEIDENTIFIER NOT NULL,
        SenderId       UNIQUEIDENTIFIER NOT NULL,
        Content        NVARCHAR(MAX)    NULL,
        MediaUrl       NVARCHAR(500)    NULL,
        MediaPublicId  NVARCHAR(255)    NULL,
        MessageType    INT              NOT NULL,
        IsDeleted      BIT              NOT NULL CONSTRAINT DF_Messages_IsDeleted DEFAULT (0),
        DeletedAt      DATETIME2        NULL,
        CreatedAt      DATETIME2        NOT NULL,

        CONSTRAINT PK_Messages PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Messages_Conversations_ConversationId FOREIGN KEY (ConversationId)
            REFERENCES dbo.Conversations (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Messages_Users_SenderId FOREIGN KEY (SenderId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Messages_ConversationId_CreatedAt_Id' AND object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_ConversationId_CreatedAt_Id
        ON dbo.Messages (ConversationId ASC, CreatedAt DESC, Id DESC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Messages_SenderId' AND object_id = OBJECT_ID(N'dbo.Messages')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Messages_SenderId
        ON dbo.Messages (SenderId ASC);
END;
GO

-- 3. Table: dbo.ConversationParticipants
IF OBJECT_ID(N'dbo.ConversationParticipants', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ConversationParticipants
    (
        ConversationId    UNIQUEIDENTIFIER NOT NULL,
        UserId            UNIQUEIDENTIFIER NOT NULL,
        Role              INT              NOT NULL,
        JoinedAt          DATETIME2        NOT NULL,
        LastReadMessageId UNIQUEIDENTIFIER NULL,
        LastReadAt        DATETIME2        NULL,

        CONSTRAINT PK_ConversationParticipants PRIMARY KEY CLUSTERED (ConversationId, UserId),
        CONSTRAINT FK_ConversationParticipants_Conversations_ConversationId FOREIGN KEY (ConversationId)
            REFERENCES dbo.Conversations (Id)
            ON DELETE CASCADE,
        CONSTRAINT FK_ConversationParticipants_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_ConversationParticipants_Messages_LastReadMessageId FOREIGN KEY (LastReadMessageId)
            REFERENCES dbo.Messages (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_ConversationParticipants_UserId_ConversationId' AND object_id = OBJECT_ID(N'dbo.ConversationParticipants')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_ConversationParticipants_UserId_ConversationId
        ON dbo.ConversationParticipants (UserId ASC, ConversationId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_ConversationParticipants_LastReadMessageId' AND object_id = OBJECT_ID(N'dbo.ConversationParticipants')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_ConversationParticipants_LastReadMessageId
        ON dbo.ConversationParticipants (LastReadMessageId ASC);
END;
GO

-- 4. Circular FK: Conversations.LastMessageId -> Messages.Id
IF OBJECT_ID(N'dbo.FK_Conversations_Messages_LastMessageId', N'F') IS NULL
BEGIN
    ALTER TABLE dbo.Conversations
        ADD CONSTRAINT FK_Conversations_Messages_LastMessageId FOREIGN KEY (LastMessageId)
            REFERENCES dbo.Messages (Id)
            ON DELETE NO ACTION;
END;
GO
