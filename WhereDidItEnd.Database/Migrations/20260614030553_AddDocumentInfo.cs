using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhereDidItEnd.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddDocumentInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DocumentInfos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ApplicationId = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentInfos", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "DocumentInfos",
                columns: new[] { "Id", "ApplicationId", "CreatedAt" },
                values: new object[] { 1, "WhereDidItEnd", new DateTime(2026, 6, 6, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DocumentInfos");
        }
    }
}
