-- ============================================================================
-- BoxChatter - Phase 3: News Feed, Media Posts, Likes & 2-Level Comments
-- Matches EF Core migration: AddPostsMediaLikesAndComments
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Table: dbo.Posts
IF OBJECT_ID(N'dbo.Posts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Posts
    (
        Id        UNIQUEIDENTIFIER NOT NULL,
        UserId    UNIQUEIDENTIFIER NOT NULL,
        Content   NVARCHAR(MAX)    NULL,
        Privacy   INT              NOT NULL,
        IsDeleted BIT              NOT NULL CONSTRAINT DF_Posts_IsDeleted DEFAULT (0),
        DeletedAt DATETIME2        NULL,
        CreatedAt DATETIME2        NOT NULL CONSTRAINT DF_Posts_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt DATETIME2        NULL,

        CONSTRAINT PK_Posts PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Posts_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Posts_IsDeleted_CreatedAt_Id' AND object_id = OBJECT_ID(N'dbo.Posts')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Posts_IsDeleted_CreatedAt_Id
        ON dbo.Posts (IsDeleted ASC, CreatedAt DESC, Id DESC)
        INCLUDE (UserId, Privacy);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Posts_UserId_IsDeleted_CreatedAt' AND object_id = OBJECT_ID(N'dbo.Posts')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Posts_UserId_IsDeleted_CreatedAt
        ON dbo.Posts (UserId ASC, IsDeleted ASC, CreatedAt DESC);
END;
GO

-- 2. Table: dbo.PostMedia
IF OBJECT_ID(N'dbo.PostMedia', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostMedia
    (
        Id        UNIQUEIDENTIFIER NOT NULL,
        PostId    UNIQUEIDENTIFIER NOT NULL,
        Url       NVARCHAR(500)    NOT NULL,
        PublicId  NVARCHAR(255)    NULL,
        MediaType INT              NOT NULL,
        Width     INT              NULL,
        Height    INT              NULL,
        SortOrder INT              NOT NULL,

        CONSTRAINT PK_PostMedia PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_PostMedia_Posts_PostId FOREIGN KEY (PostId)
            REFERENCES dbo.Posts (Id)
            ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PostMedia_PostId_SortOrder' AND object_id = OBJECT_ID(N'dbo.PostMedia')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PostMedia_PostId_SortOrder
        ON dbo.PostMedia (PostId ASC, SortOrder ASC);
END;
GO

-- 3. Table: dbo.PostLikes
IF OBJECT_ID(N'dbo.PostLikes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PostLikes
    (
        PostId    UNIQUEIDENTIFIER NOT NULL,
        UserId    UNIQUEIDENTIFIER NOT NULL,
        CreatedAt DATETIME2        NOT NULL CONSTRAINT DF_PostLikes_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT PK_PostLikes PRIMARY KEY CLUSTERED (PostId, UserId),
        CONSTRAINT FK_PostLikes_Posts_PostId FOREIGN KEY (PostId)
            REFERENCES dbo.Posts (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_PostLikes_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_PostLikes_UserId' AND object_id = OBJECT_ID(N'dbo.PostLikes')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_PostLikes_UserId
        ON dbo.PostLikes (UserId ASC);
END;
GO

-- 4. Table: dbo.Comments
IF OBJECT_ID(N'dbo.Comments', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Comments
    (
        Id              UNIQUEIDENTIFIER NOT NULL,
        PostId          UNIQUEIDENTIFIER NOT NULL,
        UserId          UNIQUEIDENTIFIER NOT NULL,
        ParentCommentId UNIQUEIDENTIFIER NULL,
        Content         NVARCHAR(1000)   NOT NULL,
        IsDeleted       BIT              NOT NULL CONSTRAINT DF_Comments_IsDeleted DEFAULT (0),
        DeletedAt       DATETIME2        NULL,
        CreatedAt       DATETIME2        NOT NULL CONSTRAINT DF_Comments_CreatedAt DEFAULT (SYSUTCDATETIME()),
        UpdatedAt       DATETIME2        NULL,

        CONSTRAINT PK_Comments PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT FK_Comments_Posts_PostId FOREIGN KEY (PostId)
            REFERENCES dbo.Posts (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Comments_Users_UserId FOREIGN KEY (UserId)
            REFERENCES dbo.Users (Id)
            ON DELETE NO ACTION,
        CONSTRAINT FK_Comments_Comments_ParentCommentId FOREIGN KEY (ParentCommentId)
            REFERENCES dbo.Comments (Id)
            ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Comments_PostId_IsDeleted_CreatedAt_Id' AND object_id = OBJECT_ID(N'dbo.Comments')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Comments_PostId_IsDeleted_CreatedAt_Id
        ON dbo.Comments (PostId ASC, IsDeleted ASC, CreatedAt ASC, Id ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Comments_ParentCommentId' AND object_id = OBJECT_ID(N'dbo.Comments')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Comments_ParentCommentId
        ON dbo.Comments (ParentCommentId ASC);
END;
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'IX_Comments_UserId' AND object_id = OBJECT_ID(N'dbo.Comments')
)
BEGIN
    CREATE NONCLUSTERED INDEX IX_Comments_UserId
        ON dbo.Comments (UserId ASC);
END;
GO
