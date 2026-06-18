using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhereDidItEnd.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddFileSearchTexts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SearchTextState",
                table: "Files",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "FileSearchTexts",
                columns: table => new
                {
                    FileId = table.Column<long>(type: "INTEGER", nullable: false),
                    Text = table.Column<string>(type: "TEXT", nullable: false),
                    CharacterCount = table.Column<int>(type: "INTEGER", nullable: false),
                    ExtractedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExtractorPluginId = table.Column<string>(type: "TEXT", maxLength: 36, nullable: false),
                    WasTruncated = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileSearchTexts", x => x.FileId);
                    table.ForeignKey(
                        name: "FK_FileSearchTexts_Files_FileId",
                        column: x => x.FileId,
                        principalTable: "Files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Files_SearchTextState",
                table: "Files",
                column: "SearchTextState");

            migrationBuilder.Sql("""
                                 CREATE VIRTUAL TABLE "FileSearchTextsFts"
                                 USING fts5(
                                     "Text",
                                     content='FileSearchTexts',
                                     content_rowid='FileId'
                                 );
                                 """);

            migrationBuilder.Sql("""
                                 CREATE TRIGGER "FileSearchTexts_ai"
                                 AFTER INSERT ON "FileSearchTexts"
                                 BEGIN
                                     INSERT INTO "FileSearchTextsFts"(rowid, "Text")
                                     VALUES (new."FileId", new."Text");
                                 END;
                                 """);

            migrationBuilder.Sql("""
                                 CREATE TRIGGER "FileSearchTexts_ad"
                                 AFTER DELETE ON "FileSearchTexts"
                                 BEGIN
                                     INSERT INTO "FileSearchTextsFts"("FileSearchTextsFts", rowid, "Text")
                                     VALUES ('delete', old."FileId", old."Text");
                                 END;
                                 """);

            migrationBuilder.Sql("""
                                 CREATE TRIGGER "FileSearchTexts_au"
                                 AFTER UPDATE ON "FileSearchTexts"
                                 BEGIN
                                     INSERT INTO "FileSearchTextsFts"("FileSearchTextsFts", rowid, "Text")
                                     VALUES ('delete', old."FileId", old."Text");
                                     INSERT INTO "FileSearchTextsFts"(rowid, "Text")
                                     VALUES (new."FileId", new."Text");
                                 END;
                                 """);

            migrationBuilder.Sql("""
                                 INSERT INTO "FileSearchTextsFts"("FileSearchTextsFts")
                                 VALUES ('rebuild');
                                 """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "FileSearchTexts_au";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "FileSearchTexts_ad";""");
            migrationBuilder.Sql("""DROP TRIGGER IF EXISTS "FileSearchTexts_ai";""");
            migrationBuilder.Sql("""DROP TABLE IF EXISTS "FileSearchTextsFts";""");

            migrationBuilder.DropTable(
                name: "FileSearchTexts");

            migrationBuilder.DropIndex(
                name: "IX_Files_SearchTextState",
                table: "Files");

            migrationBuilder.DropColumn(
                name: "SearchTextState",
                table: "Files");
        }
    }
}
