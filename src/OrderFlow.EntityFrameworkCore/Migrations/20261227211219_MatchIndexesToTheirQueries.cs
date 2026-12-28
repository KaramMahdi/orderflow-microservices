using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class MatchIndexesToTheirQueries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockMovements_Status_CreationTime",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreationTime",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_Status_CreationTime",
                table: "StockMovements",
                columns: new[] { "Status", "CreationTime" },
                filter: "[Status] = 1")
                .Annotation("SqlServer:Include", new[] { "OrderId", "StockItemId", "DeletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreationTime",
                table: "Orders",
                columns: new[] { "Status", "CreationTime" },
                descending: new[] { false, true },
                filter: "[Status] IN (1, 2)")
                .Annotation("SqlServer:Include", new[] { "CustomerId", "DeletedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockMovements_Status_CreationTime",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_Orders_Status_CreationTime",
                table: "Orders");

            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_Status_CreationTime",
                table: "StockMovements",
                columns: new[] { "Status", "CreationTime" },
                filter: "[Status] = 1")
                .Annotation("SqlServer:Include", new[] { "ProductId", "Quantity", "DeletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_Status_CreationTime",
                table: "Orders",
                columns: new[] { "Status", "CreationTime" },
                filter: "[Status] IN (1, 2)")
                .Annotation("SqlServer:Include", new[] { "CustomerId", "DeletedAt" });
        }
    }
}
