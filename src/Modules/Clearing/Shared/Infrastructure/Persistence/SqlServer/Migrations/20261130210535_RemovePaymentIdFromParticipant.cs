using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class RemovePaymentIdFromParticipant : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_agents_PaymentId_InstitutionId",
                table: "PaymentAgents");

            migrationBuilder.CreateIndex(
                name: "IX_agents_PaymentId_AccountId",
                table: "PaymentAgents",
                columns: new[] { "PaymentId", "AccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_agents_PaymentId_InstitutionId_Role",
                table: "PaymentAgents",
                columns: new[] { "PaymentId", "InstitutionId", "Role" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_agents_PaymentId_AccountId",
                table: "PaymentAgents");

            migrationBuilder.DropIndex(
                name: "IX_agents_PaymentId_InstitutionId_Role",
                table: "PaymentAgents");

            migrationBuilder.CreateIndex(
                name: "IX_agents_PaymentId_InstitutionId",
                table: "PaymentAgents",
                columns: new[] { "PaymentId", "InstitutionId" },
                unique: true);
        }
    }
}
