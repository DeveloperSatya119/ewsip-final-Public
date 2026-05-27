using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ewsip.infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProductAmazonUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AmazonUrl",
                table: "Products",
                type: "longtext",
                nullable: false,
                defaultValue: "")
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AmazonUrl",
                table: "Products");
        }
    }
}
