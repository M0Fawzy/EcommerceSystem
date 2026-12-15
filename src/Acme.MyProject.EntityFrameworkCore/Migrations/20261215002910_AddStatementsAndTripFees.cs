using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Acme.MyProject.Migrations
{
    /// <inheritdoc />
    public partial class AddStatementsAndTripFees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TripFee",
                table: "Orders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "TripFeeDate",
                table: "Orders",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TripFeeSettlementId",
                table: "Orders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TripFeeSettlements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PartyType = table.Column<int>(type: "int", nullable: false),
                    DeliveryAgentId = table.Column<int>(type: "int", nullable: true),
                    CarrierId = table.Column<int>(type: "int", nullable: true),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    TripCount = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TripFeeSettlements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TripFeeSettlements_Carriers_CarrierId",
                        column: x => x.CarrierId,
                        principalTable: "Carriers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TripFeeSettlements_DeliveryAgents_DeliveryAgentId",
                        column: x => x.DeliveryAgentId,
                        principalTable: "DeliveryAgents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_TripFeeSettlementId",
                table: "Orders",
                column: "TripFeeSettlementId");

            migrationBuilder.CreateIndex(
                name: "IX_TripFeeSettlements_CarrierId",
                table: "TripFeeSettlements",
                column: "CarrierId");

            migrationBuilder.CreateIndex(
                name: "IX_TripFeeSettlements_DeliveryAgentId",
                table: "TripFeeSettlements",
                column: "DeliveryAgentId");

            migrationBuilder.CreateIndex(
                name: "IX_TripFeeSettlements_Year_Month",
                table: "TripFeeSettlements",
                columns: new[] { "Year", "Month" });

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_TripFeeSettlements_TripFeeSettlementId",
                table: "Orders",
                column: "TripFeeSettlementId",
                principalTable: "TripFeeSettlements",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_TripFeeSettlements_TripFeeSettlementId",
                table: "Orders");

            migrationBuilder.DropTable(
                name: "TripFeeSettlements");

            migrationBuilder.DropIndex(
                name: "IX_Orders_TripFeeSettlementId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TripFee",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TripFeeDate",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "TripFeeSettlementId",
                table: "Orders");
        }
    }
}
