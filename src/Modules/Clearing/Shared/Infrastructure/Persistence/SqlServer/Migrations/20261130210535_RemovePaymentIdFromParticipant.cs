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
                name: "IX_Participants_PaymentId_InstitutionId",
                table: "Participants");

            migrationBuilder.CreateIndex(
                name: "IX_Participants_PaymentId_AccountId",
                table: "Participants",
                columns: new[] { "PaymentId", "AccountId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Participants_PaymentId_InstitutionId_Role",
                table: "Participants",
                columns: new[] { "PaymentId", "InstitutionId", "Role" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Participants_PaymentId_AccountId",
                table: "Participants");

            migrationBuilder.DropIndex(
                name: "IX_Participants_PaymentId_InstitutionId_Role",
                table: "Participants");

            migrationBuilder.CreateIndex(
                name: "IX_Participants_PaymentId_InstitutionId",
                table: "Participants",
                columns: new[] { "PaymentId", "InstitutionId" },
                unique: true);
        }
    }
}
