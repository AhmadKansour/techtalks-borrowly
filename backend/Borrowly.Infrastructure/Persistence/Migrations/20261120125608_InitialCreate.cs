using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CATEGORY",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CATEGORY", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "USER",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    PhoneNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsSuspended = table.Column<bool>(type: "bit", nullable: false),
                    SuspensionReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    SuspendedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SuspendedByUserId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_USER_USER_SuspendedByUserId",
                        column: x => x.SuspendedByUserId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EQUIPMENT",
                columns: table => new
                {
                    EquipmentId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OwnerId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    AvailabilityStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsRemoved = table.Column<bool>(type: "bit", nullable: false),
                    RemovedByUserId = table.Column<int>(type: "int", nullable: true),
                    RemovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RemovalReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EQUIPMENT", x => x.EquipmentId);
                    table.CheckConstraint("CK_EQUIPMENT_RemovalState", "(\r\n    [IsRemoved] = 0\r\n    AND [RemovedByUserId] IS NULL\r\n    AND [RemovedAt] IS NULL\r\n    AND [RemovalReason] IS NULL\r\n)\r\nOR\r\n(\r\n    [IsRemoved] = 1\r\n    AND [RemovedByUserId] IS NOT NULL\r\n    AND [RemovedAt] IS NOT NULL\r\n    AND [RemovalReason] IS NOT NULL\r\n)");
                    table.ForeignKey(
                        name: "FK_EQUIPMENT_CATEGORY_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "CATEGORY",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EQUIPMENT_USER_OwnerId",
                        column: x => x.OwnerId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EQUIPMENT_USER_RemovedByUserId",
                        column: x => x.RemovedByUserId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BORROWING_REQUEST",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<int>(type: "int", nullable: false),
                    BorrowerId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequestedDurationDays = table.Column<int>(type: "int", nullable: false),
                    ApprovedDurationDays = table.Column<int>(type: "int", nullable: true),
                    RequestedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DecidedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BORROWING_REQUEST", x => x.RequestId);
                    table.CheckConstraint("CK_BORROWING_REQUEST_ApprovedDurationDays", "[ApprovedDurationDays] IS NULL OR [ApprovedDurationDays] > 0");
                    table.CheckConstraint("CK_BORROWING_REQUEST_RequestedDurationDays", "[RequestedDurationDays] > 0");
                    table.ForeignKey(
                        name: "FK_BORROWING_REQUEST_EQUIPMENT_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "EQUIPMENT",
                        principalColumn: "EquipmentId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BORROWING_REQUEST_USER_BorrowerId",
                        column: x => x.BorrowerId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EQUIPMENT_IMAGE",
                columns: table => new
                {
                    ImageId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EquipmentId = table.Column<int>(type: "int", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EQUIPMENT_IMAGE", x => x.ImageId);
                    table.CheckConstraint("CK_EQUIPMENT_IMAGE_DisplayOrder", "[DisplayOrder] >= 0");
                    table.ForeignKey(
                        name: "FK_EQUIPMENT_IMAGE_EQUIPMENT_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "EQUIPMENT",
                        principalColumn: "EquipmentId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "HANDOVER_RECORD",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    BorrowerConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OwnerConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HANDOVER_RECORD", x => x.RequestId);
                    table.ForeignKey(
                        name: "FK_HANDOVER_RECORD_BORROWING_REQUEST_RequestId",
                        column: x => x.RequestId,
                        principalTable: "BORROWING_REQUEST",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RETURN_RECORD",
                columns: table => new
                {
                    RequestId = table.Column<int>(type: "int", nullable: false),
                    BorrowerConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OwnerConfirmedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DisputeStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DisputeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResolvedByAdminId = table.Column<int>(type: "int", nullable: true),
                    ResolutionNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RETURN_RECORD", x => x.RequestId);
                    table.CheckConstraint("CK_RETURN_RECORD_DisputeReason", "[DisputeReason] IS NULL OR LEN([DisputeReason]) <= 500");
                    table.CheckConstraint("CK_RETURN_RECORD_ResolutionNote", "[ResolutionNote] IS NULL OR LEN([ResolutionNote]) <= 1000");
                    table.ForeignKey(
                        name: "FK_RETURN_RECORD_BORROWING_REQUEST_RequestId",
                        column: x => x.RequestId,
                        principalTable: "BORROWING_REQUEST",
                        principalColumn: "RequestId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RETURN_RECORD_USER_ResolvedByAdminId",
                        column: x => x.ResolvedByAdminId,
                        principalTable: "USER",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BORROWING_REQUEST_BorrowerId",
                table: "BORROWING_REQUEST",
                column: "BorrowerId");

            migrationBuilder.CreateIndex(
                name: "IX_BORROWING_REQUEST_EquipmentId",
                table: "BORROWING_REQUEST",
                column: "EquipmentId",
                unique: true,
                filter: "[Status] IN (N'Approved', N'HandedOver')");

            migrationBuilder.CreateIndex(
                name: "IX_BORROWING_REQUEST_EquipmentId_Status",
                table: "BORROWING_REQUEST",
                columns: new[] { "EquipmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_CATEGORY_Name",
                table: "CATEGORY",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_CategoryId",
                table: "EQUIPMENT",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_IsRemoved",
                table: "EQUIPMENT",
                column: "IsRemoved");

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_OwnerId",
                table: "EQUIPMENT",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_RemovedByUserId",
                table: "EQUIPMENT",
                column: "RemovedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_EQUIPMENT_IMAGE_EquipmentId_DisplayOrder",
                table: "EQUIPMENT_IMAGE",
                columns: new[] { "EquipmentId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_RETURN_RECORD_DisputeStatus",
                table: "RETURN_RECORD",
                column: "DisputeStatus");

            migrationBuilder.CreateIndex(
                name: "IX_RETURN_RECORD_ResolvedByAdminId",
                table: "RETURN_RECORD",
                column: "ResolvedByAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_USER_Email",
                table: "USER",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_PhoneNumber",
                table: "USER",
                column: "PhoneNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_USER_SuspendedByUserId",
                table: "USER",
                column: "SuspendedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EQUIPMENT_IMAGE");

            migrationBuilder.DropTable(
                name: "HANDOVER_RECORD");

            migrationBuilder.DropTable(
                name: "RETURN_RECORD");

            migrationBuilder.DropTable(
                name: "BORROWING_REQUEST");

            migrationBuilder.DropTable(
                name: "EQUIPMENT");

            migrationBuilder.DropTable(
                name: "CATEGORY");

            migrationBuilder.DropTable(
                name: "USER");
        }
    }
}
