using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class DropUnusedIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StockMovements_ProductId_Status",
                table: "StockMovements");

            migrationBuilder.DropIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StockMovements_ProductId_Status",
                table: "StockMovements",
                columns: new[] { "ProductId", "Status" })
                .Annotation("SqlServer:Include", new[] { "Quantity", "DeletedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OrderItems_ProductId",
                table: "OrderItems",
                column: "ProductId");
        }
    }
}
