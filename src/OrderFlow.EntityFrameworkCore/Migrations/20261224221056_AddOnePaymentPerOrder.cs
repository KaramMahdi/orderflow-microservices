using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddOnePaymentPerOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "UX_Payments_OrderId",
                table: "Payments",
                column: "OrderId",
                unique: true,
                filter: "[Status] IN (1, 2, 3) AND [DeletedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_Payments_OrderId",
                table: "Payments");
        }
    }
}
