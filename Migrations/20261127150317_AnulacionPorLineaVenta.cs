using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Migrations
{
    /// <inheritdoc />
    public partial class AnulacionPorLineaVenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AnuladaEn",
                table: "venta_lineas",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CantidadAnulada",
                table: "venta_lineas",
                type: "decimal(65,30)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "MotivoAnulacion",
                table: "venta_lineas",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AnuladaEn",
                table: "venta_lineas");

            migrationBuilder.DropColumn(
                name: "CantidadAnulada",
                table: "venta_lineas");

            migrationBuilder.DropColumn(
                name: "MotivoAnulacion",
                table: "venta_lineas");
        }
    }
}
