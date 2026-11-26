using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuthenticationAndEmailVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "USER",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeletedByUserId",
                table: "USER",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailVerifiedAt",
                table: "USER",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "USER",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "USER",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsEmailVerified",
                table: "USER",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEnd",
                table: "USER",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SecurityStamp",
                table: "USER",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "EMAIL_VERIFICATION_CODE",
                columns: table => new
                {
                    VerificationCodeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    CodeHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    MaxAttempts = table.Column<int>(type: "int", nullable: false, defaultValue: 5),
                    IsUsed = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    UsedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EMAIL_VERIFICATION_CODE", x => x.VerificationCodeId);
                    table.ForeignKey(
                        name: "FK_EMAIL_VERIFICATION_CODE_USER_UserId",
                        column: x => x.UserId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "REFRESH_TOKEN",
                columns: table => new
                {
                    RefreshTokenId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByIp = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    RevokedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RevokedReason = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REFRESH_TOKEN", x => x.RefreshTokenId);
                    table.ForeignKey(
                        name: "FK_REFRESH_TOKEN_USER_UserId",
                        column: x => x.UserId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_USER_DeletedByUserId",
                table: "USER",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_USER_IsDeleted",
                table: "USER",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_EMAIL_VERIFICATION_CODE_UserId_Purpose_IsUsed",
                table: "EMAIL_VERIFICATION_CODE",
                columns: new[] { "UserId", "Purpose", "IsUsed" });

            migrationBuilder.CreateIndex(
                name: "IX_REFRESH_TOKEN_TokenHash",
                table: "REFRESH_TOKEN",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_REFRESH_TOKEN_UserId_RevokedAt",
                table: "REFRESH_TOKEN",
                columns: new[] { "UserId", "RevokedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_USER_USER_DeletedByUserId",
                table: "USER",
                column: "DeletedByUserId",
                principalTable: "USER",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_USER_USER_DeletedByUserId",
                table: "USER");

            migrationBuilder.DropTable(
                name: "EMAIL_VERIFICATION_CODE");

            migrationBuilder.DropTable(
                name: "REFRESH_TOKEN");

            migrationBuilder.DropIndex(
                name: "IX_USER_DeletedByUserId",
                table: "USER");

            migrationBuilder.DropIndex(
                name: "IX_USER_IsDeleted",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "DeletedByUserId",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "EmailVerifiedAt",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "IsEmailVerified",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "LockoutEnd",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "SecurityStamp",
                table: "USER");
        }
    }
}
