using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockIQ.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AgregarCanalVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Canal",
                table: "Ventas",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Canal",
                table: "Ventas");
        }
    }
}
