using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class RemoveAccountNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Accounts_InstitutionId_AccountNumber",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "AccountNumber",
                table: "Accounts");

            migrationBuilder.RenameIndex(
                name: "IX_Accounts_InstitutionId_Currency",
                table: "Accounts",
                newName: "UX_Accounts_InstitutionId_Currency");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "UX_Accounts_InstitutionId_Currency",
                table: "Accounts",
                newName: "IX_Accounts_InstitutionId_Currency");

            migrationBuilder.AddColumn<string>(
                name: "AccountNumber",
                table: "Accounts",
                type: "varchar(17)",
                unicode: false,
                maxLength: 17,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_InstitutionId_AccountNumber",
                table: "Accounts",
                columns: new[] { "InstitutionId", "AccountNumber" },
                unique: true);
        }
    }
}
