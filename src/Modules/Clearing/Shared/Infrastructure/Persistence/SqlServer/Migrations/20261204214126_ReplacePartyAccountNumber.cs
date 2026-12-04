using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class ReplacePartyAccountNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PaymentAgents_Accounts_AccountId_InstitutionId",
                table: "PaymentAgents");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_PaymentAgents_Id_InstitutionId",
                table: "PaymentAgents");

            migrationBuilder.DropIndex(
                name: "IX_PaymentAgents_AccountId_InstitutionId",
                table: "PaymentAgents");

            migrationBuilder.DropIndex(
                name: "IX_PaymentAgents_PaymentId_AccountId",
                table: "PaymentAgents");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Accounts_Id_InstitutionId",
                table: "Accounts");

            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "PaymentAgents");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "PaymentAgents");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AccountId",
                table: "PaymentAgents",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "PaymentAgents",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_PaymentAgents_Id_InstitutionId",
                table: "PaymentAgents",
                columns: new[] { "Id", "InstitutionId" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Accounts_Id_InstitutionId",
                table: "Accounts",
                columns: new[] { "Id", "InstitutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAgents_AccountId_InstitutionId",
                table: "PaymentAgents",
                columns: new[] { "AccountId", "InstitutionId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAgents_PaymentId_AccountId",
                table: "PaymentAgents",
                columns: new[] { "PaymentId", "AccountId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentAgents_Accounts_AccountId_InstitutionId",
                table: "PaymentAgents",
                columns: new[] { "AccountId", "InstitutionId" },
                principalTable: "Accounts",
                principalColumns: new[] { "Id", "InstitutionId" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
