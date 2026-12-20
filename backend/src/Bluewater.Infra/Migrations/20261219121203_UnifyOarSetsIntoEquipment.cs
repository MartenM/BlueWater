using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bluewater.Infra.Migrations
{
    /// <inheritdoc />
    public partial class UnifyOarSetsIntoEquipment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipment_OarSets_OarSetId",
                table: "Equipment");

            migrationBuilder.DropTable(
                name: "OarSets");

            migrationBuilder.RenameColumn(
                name: "IsBoat",
                table: "EquipmentTypes",
                newName: "ShowInOutingPlanner");

            // Drop + add rather than EF's scaffolded rename: old oar set ids would violate the new self-referencing FK.
            migrationBuilder.DropIndex(
                name: "IX_Equipment_OarSetId",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "OarSetId",
                table: "Equipment");

            migrationBuilder.AddColumn<Guid>(
                name: "ParentEquipmentId",
                table: "Equipment",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_ParentEquipmentId",
                table: "Equipment",
                column: "ParentEquipmentId");

            migrationBuilder.AddColumn<bool>(
                name: "ShowInMaterialPlanner",
                table: "EquipmentTypes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_Equipment_Equipment_ParentEquipmentId",
                table: "Equipment",
                column: "ParentEquipmentId",
                principalTable: "Equipment",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Equipment_Equipment_ParentEquipmentId",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ShowInMaterialPlanner",
                table: "EquipmentTypes");

            migrationBuilder.RenameColumn(
                name: "ShowInOutingPlanner",
                table: "EquipmentTypes",
                newName: "IsBoat");

            migrationBuilder.DropIndex(
                name: "IX_Equipment_ParentEquipmentId",
                table: "Equipment");

            migrationBuilder.DropColumn(
                name: "ParentEquipmentId",
                table: "Equipment");

            migrationBuilder.AddColumn<Guid>(
                name: "OarSetId",
                table: "Equipment",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_OarSetId",
                table: "Equipment",
                column: "OarSetId");

            migrationBuilder.CreateTable(
                name: "OarSets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ManufacturerId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Scull = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OarSets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OarSets_Manufacturers_ManufacturerId",
                        column: x => x.ManufacturerId,
                        principalTable: "Manufacturers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OarSets_ManufacturerId",
                table: "OarSets",
                column: "ManufacturerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Equipment_OarSets_OarSetId",
                table: "Equipment",
                column: "OarSetId",
                principalTable: "OarSets",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
