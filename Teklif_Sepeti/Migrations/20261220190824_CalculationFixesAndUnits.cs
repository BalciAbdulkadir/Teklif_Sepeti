using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Teklif_Sepeti.Migrations
{
    /// <inheritdoc />
    public partial class CalculationFixesAndUnits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proposals_ApplicationUserId",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "CalculatedSubtotal",
                table: "ProductServices");

            migrationBuilder.DropColumn(
                name: "CalculatedTotal",
                table: "ProductServices");

            migrationBuilder.DropColumn(
                name: "CalculatedVAT",
                table: "ProductServices");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "ProductServices",
                type: "TEXT",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "INTEGER");

            migrationBuilder.AddColumn<string>(
                name: "Unit",
                table: "ProductServices",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            // Mevcut kalemler için varsayılan birim
            migrationBuilder.Sql("UPDATE ProductServices SET Unit = 'Adet' WHERE Unit IS NULL;");

            // Eski dakika bazlı numaralarda aynı numarayı alan teklifler olabilir; unique index'ten önce ayrıştır.
            migrationBuilder.Sql(@"
                UPDATE Proposals
                SET ProposalNumber = ProposalNumber || '-' || Id
                WHERE Id NOT IN (
                    SELECT MIN(Id) FROM Proposals GROUP BY ApplicationUserId, ProposalNumber
                );");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_ApplicationUserId_ProposalNumber",
                table: "Proposals",
                columns: new[] { "ApplicationUserId", "ProposalNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Proposals_ApplicationUserId_ProposalNumber",
                table: "Proposals");

            migrationBuilder.DropColumn(
                name: "Unit",
                table: "ProductServices");

            migrationBuilder.AlterColumn<int>(
                name: "Quantity",
                table: "ProductServices",
                type: "INTEGER",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "TEXT");

            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedSubtotal",
                table: "ProductServices",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedTotal",
                table: "ProductServices",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CalculatedVAT",
                table: "ProductServices",
                type: "TEXT",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_ApplicationUserId",
                table: "Proposals",
                column: "ApplicationUserId");
        }
    }
}
