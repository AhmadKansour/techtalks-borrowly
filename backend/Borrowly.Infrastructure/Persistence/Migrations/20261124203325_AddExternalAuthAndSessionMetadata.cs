using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExternalAuthAndSessionMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_USER_PhoneNumber",
                table: "USER");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "USER",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30);

            migrationBuilder.AddColumn<string>(
                name: "AuthProvider",
                table: "USER",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Local");

            migrationBuilder.AddColumn<string>(
                name: "ExternalProviderId",
                table: "USER",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserAgent",
                table: "REFRESH_TOKEN",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_AuthProvider_ExternalProviderId",
                table: "USER",
                columns: new[] { "AuthProvider", "ExternalProviderId" },
                unique: true,
                filter: "[ExternalProviderId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_USER_PhoneNumber",
                table: "USER",
                column: "PhoneNumber",
                unique: true,
                filter: "[PhoneNumber] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_USER_AuthProvider_ExternalProviderId",
                table: "USER");

            migrationBuilder.DropIndex(
                name: "IX_USER_PhoneNumber",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "AuthProvider",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "ExternalProviderId",
                table: "USER");

            migrationBuilder.DropColumn(
                name: "UserAgent",
                table: "REFRESH_TOKEN");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "USER",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_PhoneNumber",
                table: "USER",
                column: "PhoneNumber",
                unique: true);
        }
    }
}
