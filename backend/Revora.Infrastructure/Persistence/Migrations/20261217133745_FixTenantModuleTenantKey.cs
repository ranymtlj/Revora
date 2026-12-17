using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Revora.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixTenantModuleTenantKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddForeignKey(
                name: "FK_TenantModules_Tenants_TenantId",
                table: "TenantModules",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "TenantId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TenantModules_Tenants_TenantId",
                table: "TenantModules");
        }
    }
}
