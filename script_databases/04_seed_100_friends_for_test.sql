-- ============================================================================
-- BoxChatter - Seed 100 Users & Accepted Friendships for Testing
-- Target UserId: 01a21be4-5d68-76ab-a961-bb4b86ba34a4
-- Idempotent: Safe to re-run without duplicate key errors.
-- ============================================================================
USE [BoxChatter];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
GO

DECLARE @TargetUserId UNIQUEIDENTIFIER = '01a21be4-5d68-76ab-a961-bb4b86ba34a4';
DECLARE @DefaultPasswordHash NVARCHAR(255) = N'$2a$11$dHMReThD./Z7WIzrk.RkV.cf2oz9SJVnArJZg285eRw7yMoJaC/Ya';
DECLARE @Now DATETIME2 = SYSUTCDATETIME();

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Id = @TargetUserId AND IsDeleted = 0)
BEGIN
    RAISERROR (N'Target user 01a21be4-5d68-76ab-a961-bb4b86ba34a4 does not exist or is deleted.', 16, 1);
    RETURN;
END;

BEGIN TRANSACTION;

DECLARE @Index INT = 1;
DECLARE @Suffix NVARCHAR(3);
DECLARE @Username NVARCHAR(50);
DECLARE @Email NVARCHAR(100);
DECLARE @FullName NVARCHAR(100);
DECLARE @Bio NVARCHAR(500);
DECLARE @IsOnline BIT;
DECLARE @LastSeen DATETIME2;
DECLARE @CreatedAt DATETIME2;
DECLARE @SeedUserId UNIQUEIDENTIFIER;
DECLARE @RequesterId UNIQUEIDENTIFIER;
DECLARE @AddresseeId UNIQUEIDENTIFIER;
DECLARE @FriendshipTime DATETIME2;

WHILE @Index <= 100
BEGIN
    SET @Suffix = RIGHT(N'000' + CAST(@Index AS NVARCHAR(3)), 3);
    SET @Username = N'seed_friend_' + @Suffix;
    SET @Email = N'seed_friend_' + @Suffix + N'@boxchatter.local';
    SET @FullName = N'Bạn Bè Test ' + @Suffix;
    SET @Bio = N'Tài khoản test #' + @Suffix + N' (Phase 2 Friend Graph)';
    SET @IsOnline = CASE WHEN @Index % 3 = 0 THEN 1 ELSE 0 END;
    SET @LastSeen = DATEADD(MINUTE, -(@Index * 5), @Now);
    SET @CreatedAt = DATEADD(DAY, -@Index, @Now);
    SET @SeedUserId = NULL;

    SELECT @SeedUserId = Id
    FROM dbo.Users
    WHERE Username = @Username;

    IF @SeedUserId IS NULL
    BEGIN
        SET @SeedUserId = NEWID();

        INSERT INTO dbo.Users
        (
            Id,
            Username,
            Email,
            PasswordHash,
            FullName,
            AvatarUrl,
            CoverUrl,
            Bio,
            IsOnline,
            LastSeen,
            IsDeleted,
            DeletedAt,
            CreatedAt,
            AvatarPublicId,
            CoverPublicId
        )
        VALUES
        (
            @SeedUserId,
            @Username,
            @Email,
            @DefaultPasswordHash,
            @FullName,
            NULL,
            NULL,
            @Bio,
            @IsOnline,
            @LastSeen,
            0,
            NULL,
            @CreatedAt,
            NULL,
            NULL
        );
    END
    ELSE
    BEGIN
        UPDATE dbo.Users
        SET FullName = @FullName,
            Bio = @Bio
        WHERE Id = @SeedUserId;
    END;

    -- Insert Accepted friendship (Status = 1) if no relationship exists in either direction
    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.Friendships
        WHERE (RequesterId = @TargetUserId AND AddresseeId = @SeedUserId)
           OR (RequesterId = @SeedUserId AND AddresseeId = @TargetUserId)
    )
    BEGIN
        SET @RequesterId = CASE WHEN @Index % 2 = 0 THEN @TargetUserId ELSE @SeedUserId END;
        SET @AddresseeId = CASE WHEN @Index % 2 = 0 THEN @SeedUserId ELSE @TargetUserId END;
        SET @FriendshipTime = DATEADD(HOUR, -@Index, @Now);

        INSERT INTO dbo.Friendships
        (
            Id,
            RequesterId,
            AddresseeId,
            Status,
            CreatedAt,
            UpdatedAt
        )
        VALUES
        (
            NEWID(),
            @RequesterId,
            @AddresseeId,
            1, -- FriendshipStatus.Accepted
            @FriendshipTime,
            @FriendshipTime
        );
    END;

    SET @Index += 1;
END;

COMMIT TRANSACTION;

SELECT COUNT(*) AS TotalAcceptedFriendsForTarget
FROM dbo.Friendships
WHERE Status = 1
  AND (RequesterId = @TargetUserId OR AddresseeId = @TargetUserId);
GO
