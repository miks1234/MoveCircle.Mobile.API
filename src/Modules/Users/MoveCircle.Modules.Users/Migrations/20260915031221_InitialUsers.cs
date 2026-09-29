using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MoveCircle.Modules.Users.Migrations
{
    /// <inheritdoc />
    public partial class InitialUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "users");

            migrationBuilder.CreateTable(
                name: "Users",
                schema: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    PasswordHash = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EmailConfirmedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LastSignedInAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Bio = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BroadLocation = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    PreferredActivitiesJson = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Pace = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    SkillLevel = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ShowBio = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ShowBroadLocation = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ShowPreferredActivities = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ShowPace = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ShowSkillLevel = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    ProfileImageBlobName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ProfileImageFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    ProfileImageContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ProfileImageLength = table.Column<long>(type: "bigint", nullable: true),
                    ProfileImageUpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserFollows",
                schema: "users",
                columns: table => new
                {
                    FollowerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FollowedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserFollows", x => new { x.FollowerUserId, x.FollowedUserId });
                    table.CheckConstraint("CK_UserFollows_CannotFollowSelf", "[FollowerUserId] <> [FollowedUserId]");
                    table.ForeignKey(
                        name: "FK_UserFollows_Users_FollowedUserId",
                        column: x => x.FollowedUserId,
                        principalSchema: "users",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserFollows_Users_FollowerUserId",
                        column: x => x.FollowerUserId,
                        principalSchema: "users",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserSessions",
                schema: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserSessions_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "users",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserTokens",
                schema: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserTokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserTokens_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "users",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserFollows_FollowedUserId_CreatedAtUtc",
                schema: "users",
                table: "UserFollows",
                columns: new[] { "FollowedUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UserFollows_FollowerUserId_CreatedAtUtc",
                schema: "users",
                table: "UserFollows",
                columns: new[] { "FollowerUserId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Users_NormalizedEmail",
                schema: "users",
                table: "Users",
                column: "NormalizedEmail",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSessions_TokenHash",
                schema: "users",
                table: "UserSessions",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserSessions_UserId",
                schema: "users",
                table: "UserSessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserTokens_UserId_Purpose_TokenHash",
                schema: "users",
                table: "UserTokens",
                columns: new[] { "UserId", "Purpose", "TokenHash" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserFollows",
                schema: "users");

            migrationBuilder.DropTable(
                name: "UserSessions",
                schema: "users");

            migrationBuilder.DropTable(
                name: "UserTokens",
                schema: "users");

            migrationBuilder.DropTable(
                name: "Users",
                schema: "users");
        }
    }
}
