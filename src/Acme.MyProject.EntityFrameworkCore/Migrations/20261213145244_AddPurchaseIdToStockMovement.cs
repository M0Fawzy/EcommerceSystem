using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Acme.MyProject.Migrations
{
    /// <inheritdoc />
    public partial class AddPurchaseIdToStockMovement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PurchaseId",
                table: "StockMovements",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_PurchaseId",
                table: "StockMovements",
                column: "PurchaseId");

            migrationBuilder.AddForeignKey(
                name: "FK_StockMovements_Purchases_PurchaseId",
                table: "StockMovements",
                column: "PurchaseId",
                principalTable: "Purchases",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StockMovements_Purchases_PurchaseId",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_StockMovements_PurchaseId",
                table: "StockMovements");

            migrationBuilder.DropColumn(
                name: "PurchaseId",
                table: "StockMovements");
        }
    }
}
