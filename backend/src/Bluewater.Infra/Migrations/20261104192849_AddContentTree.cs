using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bluewater.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddContentTree : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContentNodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MenuLabel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    ShowInMenu = table.Column<bool>(type: "boolean", nullable: false),
                    Visibility = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    BuiltInRouteKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ExternalUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DraftTitle = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DraftContentJson = table.Column<string>(type: "text", nullable: true),
                    DraftUpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ArchiveBatchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentNodes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ContentNodes_ContentNodes_ParentId",
                        column: x => x.ParentId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContentNodeEditorClusters",
                columns: table => new
                {
                    ContentNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberClusterId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentNodeEditorClusters", x => new { x.ContentNodeId, x.MemberClusterId });
                    table.ForeignKey(
                        name: "FK_ContentNodeEditorClusters_ContentNodes_ContentNodeId",
                        column: x => x.ContentNodeId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ContentNodeEditorClusters_MemberClusters_MemberClusterId",
                        column: x => x.MemberClusterId,
                        principalTable: "MemberClusters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ContentNodeViewClusters",
                columns: table => new
                {
                    ContentNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberClusterId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentNodeViewClusters", x => new { x.ContentNodeId, x.MemberClusterId });
                    table.ForeignKey(
                        name: "FK_ContentNodeViewClusters_ContentNodes_ContentNodeId",
                        column: x => x.ContentNodeId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ContentNodeViewClusters_MemberClusters_MemberClusterId",
                        column: x => x.MemberClusterId,
                        principalTable: "MemberClusters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PageAssets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Size = table.Column<long>(type: "bigint", nullable: false),
                    OriginalFileId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayFileId = table.Column<Guid>(type: "uuid", nullable: true),
                    ThumbnailFileId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    FailureReason = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PageAssets_ContentNodes_ContentNodeId",
                        column: x => x.ContentNodeId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PageAssets_StoredFiles_DisplayFileId",
                        column: x => x.DisplayFileId,
                        principalTable: "StoredFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PageAssets_StoredFiles_OriginalFileId",
                        column: x => x.OriginalFileId,
                        principalTable: "StoredFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PageAssets_StoredFiles_ThumbnailFileId",
                        column: x => x.ThumbnailFileId,
                        principalTable: "StoredFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PageRedirects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OldPath = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    ContentNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageRedirects", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PageRedirects_ContentNodes_ContentNodeId",
                        column: x => x.ContentNodeId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PageRevisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentNodeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContentJson = table.Column<string>(type: "text", nullable: false),
                    PublishedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageRevisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PageRevisions_ContentNodes_ContentNodeId",
                        column: x => x.ContentNodeId,
                        principalTable: "ContentNodes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContentNodeEditorClusters_MemberClusterId",
                table: "ContentNodeEditorClusters",
                column: "MemberClusterId");

            migrationBuilder.CreateIndex(
                name: "IX_ContentNodes_ArchiveBatchId",
                table: "ContentNodes",
                column: "ArchiveBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_ContentNodes_ParentId",
                table: "ContentNodes",
                column: "ParentId");

            migrationBuilder.CreateIndex(
                name: "IX_ContentNodeViewClusters_MemberClusterId",
                table: "ContentNodeViewClusters",
                column: "MemberClusterId");

            migrationBuilder.CreateIndex(
                name: "IX_PageAssets_ContentNodeId",
                table: "PageAssets",
                column: "ContentNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_PageAssets_DisplayFileId",
                table: "PageAssets",
                column: "DisplayFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PageAssets_OriginalFileId",
                table: "PageAssets",
                column: "OriginalFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PageAssets_ThumbnailFileId",
                table: "PageAssets",
                column: "ThumbnailFileId");

            migrationBuilder.CreateIndex(
                name: "IX_PageRedirects_ContentNodeId",
                table: "PageRedirects",
                column: "ContentNodeId");

            migrationBuilder.CreateIndex(
                name: "IX_PageRedirects_OldPath",
                table: "PageRedirects",
                column: "OldPath");

            migrationBuilder.CreateIndex(
                name: "IX_PageRevisions_ContentNodeId_Number",
                table: "PageRevisions",
                columns: new[] { "ContentNodeId", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContentNodeEditorClusters");

            migrationBuilder.DropTable(
                name: "ContentNodeViewClusters");

            migrationBuilder.DropTable(
                name: "PageAssets");

            migrationBuilder.DropTable(
                name: "PageRedirects");

            migrationBuilder.DropTable(
                name: "PageRevisions");

            migrationBuilder.DropTable(
                name: "ContentNodes");
        }
    }
}
