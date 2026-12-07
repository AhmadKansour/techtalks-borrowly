using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBorrowingChat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BORROWING_CHAT",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    IsAdminReviewRequested = table.Column<bool>(type: "bit", nullable: false),
                    AdminReviewRequestedByUserId = table.Column<int>(type: "int", nullable: true),
                    AdminReviewReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AdminReviewRequestedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsBlocked = table.Column<bool>(type: "bit", nullable: false),
                    BlockedByAdminId = table.Column<int>(type: "int", nullable: true),
                    BlockReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BlockedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedByAdminId = table.Column<int>(type: "int", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BORROWING_CHAT", x => x.RequestId);
                    table.ForeignKey(
                        name: "FK_BORROWING_CHAT_BORROWING_REQUEST_RequestId",
                        column: x => x.RequestId,
                        principalTable: "BORROWING_REQUEST",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CHAT_MESSAGE",
                columns: table => new
                {
                    ChatMessageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    SenderUserId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SentAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CHAT_MESSAGE", x => x.ChatMessageId);
                    table.ForeignKey(
                        name: "FK_CHAT_MESSAGE_BORROWING_CHAT_RequestId",
                        column: x => x.RequestId,
                        principalTable: "BORROWING_CHAT",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CHAT_MESSAGE_USER_SenderUserId",
                        column: x => x.SenderUserId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BORROWING_CHAT_IsAdminReviewRequested_IsDeleted",
                table: "BORROWING_CHAT",
                columns: new[] { "IsAdminReviewRequested", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_CHAT_MESSAGE_RequestId_SentAt",
                table: "CHAT_MESSAGE",
                columns: new[] { "RequestId", "SentAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CHAT_MESSAGE_SenderUserId",
                table: "CHAT_MESSAGE",
                column: "SenderUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CHAT_MESSAGE");

            migrationBuilder.DropTable(
                name: "BORROWING_CHAT");
        }
    }
}
