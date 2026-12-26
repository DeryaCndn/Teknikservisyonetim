using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teknikservisyonetim.Migrations
{
    /// <inheritdoc />
    public partial class AddTechnicianName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TechnicianName",
                table: "ServiceRecords",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TechnicianName",
                table: "ServiceRecords");
        }
    }
}
