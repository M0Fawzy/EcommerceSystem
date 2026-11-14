using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Acme.MyProject.Migrations
{
    /// <inheritdoc />
    public partial class SeedOpeningBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
        INSERT INTO StockMovements (ProductId, Type, Quantity, Date)
        SELECT i.ProductId, 0, i.CurrentStock, GETDATE()
        FROM Inventories i
        WHERE i.CurrentStock > 0
          AND NOT EXISTS (SELECT 1 FROM StockMovements m WHERE m.ProductId = i.ProductId);");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM StockMovements WHERE Type = 0;");
        }
    }
}
