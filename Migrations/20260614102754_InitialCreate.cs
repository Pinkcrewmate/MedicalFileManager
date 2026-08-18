using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sync___Proiect_de_licenta.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SyncJobs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    LocalFolderPath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    CloudFolderId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    CloudFolderName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Direction = table.Column<int>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastRunAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IsEnabled = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncJobs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FileMetadataEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SyncJobId = table.Column<int>(type: "INTEGER", nullable: false),
                    RelativePath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    LocalPath = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    CloudFileId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    CloudParentFolderId = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                    Hash = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "INTEGER", nullable: false),
                    LastModifiedLocal = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastModifiedCloud = table.Column<DateTime>(type: "TEXT", nullable: true),
                    LastSyncedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileMetadataEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FileMetadataEntries_SyncJobs_SyncJobId",
                        column: x => x.SyncJobId,
                        principalTable: "SyncJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SyncLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    SyncJobId = table.Column<int>(type: "INTEGER", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    UploadedFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    DownloadedFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    SkippedFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    DeletedFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    FailedFiles = table.Column<int>(type: "INTEGER", nullable: false),
                    Message = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SyncLogs_SyncJobs_SyncJobId",
                        column: x => x.SyncJobId,
                        principalTable: "SyncJobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FileMetadataEntries_SyncJobId_RelativePath",
                table: "FileMetadataEntries",
                columns: new[] { "SyncJobId", "RelativePath" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SyncLogs_SyncJobId",
                table: "SyncLogs",
                column: "SyncJobId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FileMetadataEntries");

            migrationBuilder.DropTable(
                name: "SyncLogs");

            migrationBuilder.DropTable(
                name: "SyncJobs");
        }
    }
}
