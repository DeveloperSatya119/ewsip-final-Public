using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ewsip.infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOrderRefundDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RefundMode",
                table: "Orders",
                type: "longtext",
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<string>(
                name: "RefundUtrNumber",
                table: "Orders",
                type: "longtext",
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RefundMode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "RefundUtrNumber",
                table: "Orders");
        }
    }
}
