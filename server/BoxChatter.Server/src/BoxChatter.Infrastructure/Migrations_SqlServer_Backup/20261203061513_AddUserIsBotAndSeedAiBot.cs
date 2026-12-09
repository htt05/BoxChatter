using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BoxChatter.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIsBotAndSeedAiBot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBot",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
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
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DELETE FROM dbo.Users
                WHERE Id = '01900000-0000-7000-8000-000000000001';
                """);

            migrationBuilder.DropColumn(
                name: "IsBot",
                table: "Users");
        }
    }
}
