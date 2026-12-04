using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreventDuplicatePendingBorrowingRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_BORROWING_REQUEST_Pending",
                table: "BORROWING_REQUEST",
                columns: new[] { "EquipmentId", "BorrowerId" },
                unique: true,
                filter: "[Status] = N'Pending'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_BORROWING_REQUEST_Pending",
                table: "BORROWING_REQUEST");
        }
    }
}
