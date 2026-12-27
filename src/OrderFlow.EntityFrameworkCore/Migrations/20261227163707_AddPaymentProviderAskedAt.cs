using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.EntityFrameworkCore.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentProviderAskedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ProviderAskedAt",
                table: "Payments",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_ProviderAskedAt",
                table: "Payments",
                column: "ProviderAskedAt",
                filter: "[ProviderAskedAt] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_ProviderAskedAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "ProviderAskedAt",
                table: "Payments");
        }
    }
}
