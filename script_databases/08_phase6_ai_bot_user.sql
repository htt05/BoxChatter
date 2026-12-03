-- ============================================================================
-- BoxChatter - Phase 6: AI Chatbot Support (Users.IsBot + Seed BoxChatter AI)
-- Matches EF Core migration: AddUserIsBotAndSeedAiBot
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- 1. Add IsBot column to dbo.Users
IF COL_LENGTH(N'dbo.Users', N'IsBot') IS NULL
BEGIN
    ALTER TABLE dbo.Users
        ADD IsBot BIT NOT NULL CONSTRAINT DF_Users_IsBot DEFAULT (0);
END;
GO

-- 2. Seed fixed BoxChatter AI system user
IF NOT EXISTS (
    SELECT 1 FROM dbo.Users
    WHERE Id = '01900000-0000-7000-8000-000000000001'
       OR Username = N'boxchatter_ai'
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
        '01900000-0000-7000-8000-000000000001',
        N'boxchatter_ai',
        N'ai@boxchatter.local',
        N'!BOT_ACCOUNT_LOGIN_DISABLED!',
        N'BoxChatter AI',
        NULL,
        N'Trợ lý AI thông minh của BoxChatter — luôn sẵn sàng hỗ trợ bạn.',
        1,
        1,
        0,
        SYSUTCDATETIME()
    );
END;
GO
