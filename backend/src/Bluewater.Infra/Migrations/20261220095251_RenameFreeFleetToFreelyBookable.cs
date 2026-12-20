using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bluewater.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RenameFreeFleetToFreelyBookable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FreeFleet",
                table: "Equipment",
                newName: "FreelyBookable");

            migrationBuilder.Sql("""UPDATE "ContentNodes" SET "BuiltInRouteKey" = 'tools.material' WHERE "BuiltInRouteKey" = 'tools.fleet';""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FreelyBookable",
                table: "Equipment",
                newName: "FreeFleet");

            migrationBuilder.Sql("""UPDATE "ContentNodes" SET "BuiltInRouteKey" = 'tools.fleet' WHERE "BuiltInRouteKey" = 'tools.material';""");
        }
    }
}
