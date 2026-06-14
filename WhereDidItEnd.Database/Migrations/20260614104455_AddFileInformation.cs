using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhereDidItEnd.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddFileInformation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Information",
                table: "Files",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Information",
                table: "Files");
        }
    }
}
