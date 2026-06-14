using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WhereDidItEnd.Database.Migrations
{
    /// <inheritdoc />
    public partial class FinalizeDbContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Files",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Hash = table.Column<byte[]>(type: "BLOB", maxLength: 16, nullable: false),
                    Size = table.Column<ulong>(type: "INTEGER", nullable: false),
                    Thumbnail = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Icon = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    MimeType = table.Column<string>(type: "TEXT", nullable: false),
                    VirusScanned = table.Column<bool>(type: "INTEGER", nullable: false),
                    VirusName = table.Column<string>(type: "TEXT", nullable: true),
                    FirstSeenAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    EXIF = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Files", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tags",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Volumes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 255, nullable: false),
                    LastMountPoint = table.Column<string>(type: "TEXT", maxLength: 4096, nullable: false),
                    SerialNumber = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    LastScanned = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Icon = table.Column<byte[]>(type: "BLOB", nullable: true),
                    Type = table.Column<int>(type: "INTEGER", nullable: false),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Location = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Volumes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FileNodes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VolumeId = table.Column<int>(type: "INTEGER", nullable: false),
                    FileId = table.Column<long>(type: "INTEGER", nullable: false),
                    Filename = table.Column<string>(type: "TEXT", nullable: false),
                    Path = table.Column<string>(type: "TEXT", nullable: false),
                    Size = table.Column<ulong>(type: "INTEGER", nullable: false),
                    LastAccessed = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastModified = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Created = table.Column<DateTime>(type: "TEXT", nullable: true),
                    BackedUp = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastChanged = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Gid = table.Column<uint>(type: "INTEGER", nullable: true),
                    Uid = table.Column<uint>(type: "INTEGER", nullable: true),
                    Mode = table.Column<int>(type: "INTEGER", nullable: false),
                    Attributes = table.Column<int>(type: "INTEGER", nullable: false),
                    DeviceMajor = table.Column<uint>(type: "INTEGER", nullable: true),
                    DeviceMinor = table.Column<uint>(type: "INTEGER", nullable: true),
                    UnixAttributes = table.Column<ulong>(type: "INTEGER", nullable: false),
                    Comments = table.Column<string>(type: "TEXT", nullable: true),
                    DateAdded = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileNodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FileNodes_Files_FileId",
                        column: x => x.FileId,
                        principalTable: "Files",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FileNodes_Volumes_VolumeId",
                        column: x => x.VolumeId,
                        principalTable: "Volumes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FileNodeTags",
                columns: table => new
                {
                    FileNodeId = table.Column<long>(type: "INTEGER", nullable: false),
                    TagId = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileNodeTags", x => new { x.FileNodeId, x.TagId });
                    table.ForeignKey(
                        name: "FK_FileNodeTags_FileNodes_FileNodeId",
                        column: x => x.FileNodeId,
                        principalTable: "FileNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FileNodeTags_Tags_TagId",
                        column: x => x.TagId,
                        principalTable: "Tags",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_Comments",
                table: "FileNodes",
                column: "Comments");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_FileId",
                table: "FileNodes",
                column: "FileId");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_Filename",
                table: "FileNodes",
                column: "Filename");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_Path",
                table: "FileNodes",
                column: "Path");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_VolumeId",
                table: "FileNodes",
                column: "VolumeId");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodes_VolumeId_FileId",
                table: "FileNodes",
                columns: new[] { "VolumeId", "FileId" });

            migrationBuilder.CreateIndex(
                name: "IX_FileNodeTags_FileNodeId",
                table: "FileNodeTags",
                column: "FileNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_FileNodeTags_TagId",
                table: "FileNodeTags",
                column: "TagId");

            migrationBuilder.CreateIndex(
                name: "IX_Files_Hash",
                table: "Files",
                column: "Hash");

            migrationBuilder.CreateIndex(
                name: "IX_Files_Size",
                table: "Files",
                column: "Size");

            migrationBuilder.CreateIndex(
                name: "IX_Tags_Name",
                table: "Tags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Volumes_Description",
                table: "Volumes",
                column: "Description");

            migrationBuilder.CreateIndex(
                name: "IX_Volumes_SerialNumber",
                table: "Volumes",
                column: "SerialNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FileNodeTags");

            migrationBuilder.DropTable(
                name: "FileNodes");

            migrationBuilder.DropTable(
                name: "Tags");

            migrationBuilder.DropTable(
                name: "Files");

            migrationBuilder.DropTable(
                name: "Volumes");
        }
    }
}
