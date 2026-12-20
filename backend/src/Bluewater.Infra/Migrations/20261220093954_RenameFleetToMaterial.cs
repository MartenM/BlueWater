using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bluewater.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RenameFleetToMaterial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Permissions are stored by name. The menu label is only renamed if it still has its seeded value.
            migrationBuilder.Sql("""
                UPDATE "UserGroupPermissions" SET "Permission" = 'MaterialView' WHERE "Permission" = 'FleetView';
                UPDATE "UserGroupPermissions" SET "Permission" = 'MaterialModify' WHERE "Permission" = 'FleetModify';
                UPDATE "ContentNodes" SET "MenuLabel" = 'Materiaalbeheer' WHERE "BuiltInRouteKey" = 'tools.fleet' AND "MenuLabel" = 'Vloot beheer';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "UserGroupPermissions" SET "Permission" = 'FleetView' WHERE "Permission" = 'MaterialView';
                UPDATE "UserGroupPermissions" SET "Permission" = 'FleetModify' WHERE "Permission" = 'MaterialModify';
                UPDATE "ContentNodes" SET "MenuLabel" = 'Vloot beheer' WHERE "BuiltInRouteKey" = 'tools.fleet' AND "MenuLabel" = 'Materiaalbeheer';
                """);
        }
    }
}
