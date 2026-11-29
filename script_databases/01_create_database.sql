-- ============================================================================
-- BoxChatter - Create Database (SQL Server 2022 / LocalDB)
-- Note: appsettings.Development.json uses "BoxChatter".
--       If using Docker with appsettings.Development.Example.json, change to "BoxChatterDb".
-- ============================================================================

IF DB_ID(N'BoxChatter') IS NULL
BEGIN
    CREATE DATABASE [BoxChatter];
END;
GO

USE [BoxChatter];
GO
