using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventario.Migrations
{
    /// <inheritdoc />
    public partial class AgregarReembolsoLineas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "reembolso_lineas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    EmpresaId = table.Column<int>(type: "int", nullable: false),
                    VentaId = table.Column<int>(type: "int", nullable: false),
                    VentaLineaId = table.Column<int>(type: "int", nullable: false),
                    EntradaLineaId = table.Column<int>(type: "int", nullable: false),
                    Articulo = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    Lote = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    CantidadDevuelta = table.Column<decimal>(type: "decimal(18,3)", precision: 18, scale: 3, nullable: false),
                    SubtotalDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ItbisDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TotalDevuelto = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Motivo = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    FechaHora = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reembolso_lineas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_reembolso_lineas_entrada_lineas_EntradaLineaId",
                        column: x => x.EntradaLineaId,
                        principalTable: "entrada_lineas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reembolso_lineas_venta_lineas_VentaLineaId",
                        column: x => x.VentaLineaId,
                        principalTable: "venta_lineas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_reembolso_lineas_ventas_VentaId",
                        column: x => x.VentaId,
                        principalTable: "ventas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_reembolso_lineas_EmpresaId_FechaHora",
                table: "reembolso_lineas",
                columns: new[] { "EmpresaId", "FechaHora" });

            migrationBuilder.CreateIndex(
                name: "IX_reembolso_lineas_EntradaLineaId",
                table: "reembolso_lineas",
                column: "EntradaLineaId");

            migrationBuilder.CreateIndex(
                name: "IX_reembolso_lineas_VentaId",
                table: "reembolso_lineas",
                column: "VentaId");

            migrationBuilder.CreateIndex(
                name: "IX_reembolso_lineas_VentaLineaId",
                table: "reembolso_lineas",
                column: "VentaLineaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "reembolso_lineas");
        }
    }
}
