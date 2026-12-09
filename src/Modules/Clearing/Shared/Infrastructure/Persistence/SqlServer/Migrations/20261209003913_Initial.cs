using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnePlatform.Clearing.Shared.Infrastructure.Persistence.SqlServer.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Payments_Sender_Message_EndToEnd",
                table: "Payments");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_Sender_Message",
                table: "Payments",
                columns: new[] { "SenderInstitutionId", "MessageId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Payments_Sender_Message",
                table: "Payments");

            migrationBuilder.CreateIndex(
                name: "UX_Payments_Sender_Message_EndToEnd",
                table: "Payments",
                columns: new[] { "SenderInstitutionId", "MessageId", "EndToEndId" },
                unique: true,
                filter: "[EndToEndId] <> 'NOTPROVIDED'");
        }
    }
}
