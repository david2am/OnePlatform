using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class AddTagToRoutinNumberUniquenessRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "IX_Institutions_RoutingNumber",
                table: "Institutions",
                newName: "UX_Institutions_RoutingNumber");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "UX_Institutions_RoutingNumber",
                table: "Institutions",
                newName: "IX_Institutions_RoutingNumber");
        }
    }
}
