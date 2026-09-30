using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bluewater.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AddAlbumAgendaLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AgendaItemId",
                table: "PhotoAlbums",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PhotoAlbums_AgendaItemId",
                table: "PhotoAlbums",
                column: "AgendaItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_PhotoAlbums_AgendaItems_AgendaItemId",
                table: "PhotoAlbums",
                column: "AgendaItemId",
                principalTable: "AgendaItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PhotoAlbums_AgendaItems_AgendaItemId",
                table: "PhotoAlbums");

            migrationBuilder.DropIndex(
                name: "IX_PhotoAlbums_AgendaItemId",
                table: "PhotoAlbums");

            migrationBuilder.DropColumn(
                name: "AgendaItemId",
                table: "PhotoAlbums");
        }
    }
}
