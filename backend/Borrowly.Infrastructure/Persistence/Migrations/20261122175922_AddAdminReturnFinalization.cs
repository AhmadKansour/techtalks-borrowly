using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Borrowly.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdminReturnFinalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FinalizedByAdminId",
                table: "RETURN_RECORD",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RETURN_RECORD_FinalizedByAdminId",
                table: "RETURN_RECORD",
                column: "FinalizedByAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_RETURN_RECORD_USER_FinalizedByAdminId",
                table: "RETURN_RECORD",
                column: "FinalizedByAdminId",
                principalTable: "USER",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_RETURN_RECORD_USER_FinalizedByAdminId",
                table: "RETURN_RECORD");

            migrationBuilder.DropIndex(
                name: "IX_RETURN_RECORD_FinalizedByAdminId",
                table: "RETURN_RECORD");

            migrationBuilder.DropColumn(
                name: "FinalizedByAdminId",
                table: "RETURN_RECORD");
        }
    }
}
