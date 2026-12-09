-- ============================================================================
-- BoxChatter - Shared Conversation Theme Color
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Conversations', N'ThemeColor') IS NULL
BEGIN
    ALTER TABLE dbo.Conversations ADD ThemeColor NVARCHAR(16) NULL;
END;
GO
