using System.Globalization;
using Inventario.Data;
using Inventario.Models;
using Inventario.ViewModels;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Inventario.Services;

public class EstadisticasService : IEstadisticasService
{
    private static readonly CultureInfo EsDo = new("es-DO");
    private readonly AppDbContext _db;

    public EstadisticasService(AppDbContext db)
    {
        _db = db;
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static DateOnly HoyRd() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4));
    private static DateOnly ADateOnlyRd(DateTime utc) => DateOnly.FromDateTime(utc.AddHours(-4));

    public async Task<EstadisticasIndexViewModel> ObtenerEstadisticasAsync(int empresaId, DateOnly? desde, DateOnly? hasta)
    {
        var hoy = HoyRd();
        var fHasta = hasta ?? hoy;
        var fDesde = desde ?? hoy.AddDays(-29);
        if (fDesde > fHasta) (fDesde, fHasta) = (fHasta, fDesde);

        var ventasEmpresa = await _db.Ventas.AsNoTracking()
            .Where(v => v.EmpresaId == empresaId)
            .Include(v => v.Lineas)
            .ToListAsync();

        var reembolsosLinea = await _db.ReembolsoLineas.AsNoTracking()
            .Where(r => r.EmpresaId == empresaId)
            .ToListAsync();

        var costosPorEntradaLinea = await _db.EntradaLineas.AsNoTracking()
            .Where(l => _db.Entradas.Any(e => e.Id == l.EntradaInventarioId && e.EmpresaId == empresaId))
            .ToDictionaryAsync(l => l.Id, l => new { l.PrecioUnitario, l.Emoji });

        // Reembolsos totales por venta (facturas anuladas + devoluciones de línea)
        var reembolsosPorVenta = reembolsosLinea
            .GroupBy(r => r.VentaId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.TotalDevuelto));

        var ventasEnRango = ventasEmpresa
            .Where(v => { var d = ADateOnlyRd(v.FechaHora); return d >= fDesde && d <= fHasta; })
            .ToList();

        var emitidasEnRango = ventasEnRango.Where(v => v.Estado != Venta.Anulada).ToList();
        var anuladasEnRango = ventasEnRango.Where(v => v.Estado == Venta.Anulada).ToList();

        var reembolsosLineasEnRango = reembolsosLinea
            .Where(r => { var d = ADateOnlyRd(r.FechaHora); return d >= fDesde && d <= fHasta; })
            .ToList();

        var totalEmitidas = emitidasEnRango.Sum(v => v.Total);
        var totalAnuladas = anuladasEnRango.Sum(v => v.Total);
        var totalReembolsosLineas = reembolsosLineasEnRango.Sum(r => r.TotalDevuelto);
        var totalReembolsos = totalAnuladas + totalReembolsosLineas;

        // Ranking de productos (subidas vs bajadas)
        var lineasEmitidas = emitidasEnRango.SelectMany(v => v.Lineas).ToList();
        var devueltoPorVentaLinea = reembolsosLinea
            .GroupBy(r => r.VentaLineaId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.CantidadDevuelta));

        var agrupadoProductos = lineasEmitidas
            .GroupBy(l => l.Descripcion)
            .Select(g =>
            {
                var netoUnidades = g.Sum(x => Math.Max(0m, x.Cantidad - (devueltoPorVentaLinea.TryGetValue(x.Id, out var dev) ? dev : 0m)));
                var ingreso = g.Sum(x => x.Total);
                var costo = g.Sum(x =>
                {
                    var unitCost = costosPorEntradaLinea.TryGetValue(x.EntradaLineaId, out var info) ? info.PrecioUnitario : 0m;
                    return unitCost * x.Cantidad;
                });
                var emoji = g.Select(x => costosPorEntradaLinea.TryGetValue(x.EntradaLineaId, out var info) ? info.Emoji : "📦")
                             .FirstOrDefault() ?? "📦";
                var margenNeto = ingreso - costo;
                var margenPct = ingreso > 0 ? Math.Round((margenNeto / ingreso) * 100m, 1) : 0m;

                return new RankingProductoDto
                {
                    Articulo = g.Key,
                    Emoji = emoji,
                    UnidadesVendidas = netoUnidades,
                    IngresoBruto = ingreso,
                    CostoEstimado = costo,
                    MargenNeto = margenNeto,
                    MargenPorcentaje = margenPct
                };
            })
            .ToList();

        var topMasVendidos = agrupadoProductos
            .OrderByDescending(p => p.UnidadesVendidas)
            .ThenByDescending(p => p.IngresoBruto)
            .Take(5)
            .ToList();

        var bajadas = agrupadoProductos
            .OrderBy(p => p.MargenNeto)
            .ThenBy(p => p.UnidadesVendidas)
            .Take(5)
            .ToList();

        // Serie diaria dentro del rango
        var serieDiaria = new List<SerieDiariaDto>();
        for (var d = fDesde; d <= fHasta; d = d.AddDays(1))
        {
            var vDia = ventasEmpresa.Where(v => v.Estado != Venta.Anulada && ADateOnlyRd(v.FechaHora) == d).Sum(v => v.Total);
            var aDia = ventasEmpresa.Where(v => v.Estado == Venta.Anulada && ADateOnlyRd(v.FechaHora) == d).Sum(v => v.Total);
            var rDia = reembolsosLinea.Where(r => ADateOnlyRd(r.FechaHora) == d).Sum(r => r.TotalDevuelto);
            var rebDia = aDia + rDia;
            serieDiaria.Add(new SerieDiariaDto
            {
                Fecha = d.ToString("dd/MM"),
                Ventas = vDia,
                Reembolsos = rebDia,
                Neta = vDia - rebDia
            });
        }

        // Acordeones Mes -> Semanas (incluyendo semana actual aunque no haya terminado)
        var meses = ConstruirMesesYSemanas(ventasEmpresa, reembolsosLinea, hoy, fDesde, fHasta);

        return new EstadisticasIndexViewModel
        {
            Desde = fDesde,
            Hasta = fHasta,
            TotalVentasEmitidas = totalEmitidas,
            TotalReembolsos = totalReembolsos,
            VentaNeta = totalEmitidas - totalReembolsos,
            FacturasEmitidas = emitidasEnRango.Count,
            FacturasAnuladas = anuladasEnRango.Count,
            ReembolsosIndividuales = reembolsosLineasEnRango.Count,
            TopMasVendidos = topMasVendidos,
            BajadasMargenYLentaSalida = bajadas,
            Meses = meses,
            SerieDiaria = serieDiaria
        };
    }

    private static List<MesEstadisticaDto> ConstruirMesesYSemanas(
        List<Venta> ventas, List<ReembolsoLinea> reembolsos, DateOnly hoy, DateOnly desde, DateOnly hasta)
    {
        var inicioMes = new DateOnly(desde.Year, desde.Month, 1);
        var finMes = new DateOnly(hasta.Year, hasta.Month, 1);
        var resultado = new List<MesEstadisticaDto>();

        for (var cursor = finMes; cursor >= inicioMes; cursor = cursor.AddMonths(-1))
        {
            var diasEnMes = DateTime.DaysInMonth(cursor.Year, cursor.Month);
            var semanas = new List<SemanaEstadisticaDto>();
            var numSemana = 1;

            for (var dia = 1; dia <= diasEnMes; dia += 7)
            {
                var ini = new DateOnly(cursor.Year, cursor.Month, dia);
                var fin = new DateOnly(cursor.Year, cursor.Month, Math.Min(dia + 6, diasEnMes));

                // No mostrar semanas futuras que aún no han comenzado
                if (ini > hoy) continue;

                var esActual = hoy >= ini && hoy <= fin;

                var vSem = ventas.Where(v =>
                {
                    var d = ADateOnlyRd(v.FechaHora);
                    return v.Estado != Venta.Anulada && d >= ini && d <= fin;
                }).ToList();

                var aSem = ventas.Where(v =>
                {
                    var d = ADateOnlyRd(v.FechaHora);
                    return v.Estado == Venta.Anulada && d >= ini && d <= fin;
                }).Sum(v => v.Total);

                var rSem = reembolsos.Where(r =>
                {
                    var d = ADateOnlyRd(r.FechaHora);
                    return d >= ini && d <= fin;
                }).Sum(r => r.TotalDevuelto);

                var emitidasSem = vSem.Sum(v => v.Total);
                var rebSem = aSem + rSem;

                semanas.Add(new SemanaEstadisticaDto
                {
                    NumeroSemana = numSemana++,
                    Inicio = ini,
                    Fin = fin,
                    EsSemanaActual = esActual,
                    EtiquetaRango = $"{ini:dd/MM} al {fin:dd/MM}",
                    VentasEmitidas = emitidasSem,
                    Reembolsos = rebSem,
                    VentaNeta = emitidasSem - rebSem,
                    CantidadFacturas = vSem.Count
                });
            }

            var ventasMes = semanas.Sum(s => s.VentasEmitidas);
            var rebMes = semanas.Sum(s => s.Reembolsos);
            var nombreMes = cursor.ToDateTime(TimeOnly.MinValue).ToString("MMMM yyyy", EsDo);

            resultado.Add(new MesEstadisticaDto
            {
                Anio = cursor.Year,
                Mes = cursor.Month,
                EtiquetaMes = char.ToUpper(nombreMes[0], EsDo) + nombreMes[1..],
                VentasEmitidas = ventasMes,
                Reembolsos = rebMes,
                VentaNeta = ventasMes - rebMes,
                Semanas = semanas.OrderByDescending(s => s.Inicio).ToList()
            });
        }

        return resultado;
    }

    public async Task<(byte[] PdfBytes, string NombreArchivo)> GenerarPdfSemanalAsync(
        int empresaId, DateOnly inicioSemana, DateOnly finSemana)
    {
        if (inicioSemana > finSemana) (inicioSemana, finSemana) = (finSemana, inicioSemana);

        var empresa = await _db.Empresas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == empresaId);
        var nombreEmpresa = empresa?.NombreEmpresa ?? "Empresa";

        var ventas = await _db.Ventas.AsNoTracking()
            .Where(v => v.EmpresaId == empresaId)
            .Include(v => v.Lineas)
            .ToListAsync();

        var reembolsos = await _db.ReembolsoLineas.AsNoTracking()
            .Where(r => r.EmpresaId == empresaId)
            .ToListAsync();

        var emitidas = ventas.Where(v =>
        {
            var d = ADateOnlyRd(v.FechaHora);
            return v.Estado != Venta.Anulada && d >= inicioSemana && d <= finSemana;
        }).OrderByDescending(v => v.FechaHora).ToList();

        var anuladas = ventas.Where(v =>
        {
            var d = ADateOnlyRd(v.FechaHora);
            return v.Estado == Venta.Anulada && d >= inicioSemana && d <= finSemana;
        }).ToList();

        var devLineas = reembolsos.Where(r =>
        {
            var d = ADateOnlyRd(r.FechaHora);
            return d >= inicioSemana && d <= finSemana;
        }).ToList();

        var totalBruto = emitidas.Sum(v => v.Total);
        var totalReb = anuladas.Sum(v => v.Total) + devLineas.Sum(r => r.TotalDevuelto);
        var totalNeto = totalBruto - totalReb;

        var bytes = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontSize(10).FontColor(Colors.Grey.Darken4));

                page.Header().Column(col =>
                {
                    col.Item().Text(nombreEmpresa).FontSize(17).Bold().FontColor("#5c162e");
                    col.Item().Text($"Reporte Semanal de Ventas ({inicioSemana:dd/MM/yyyy} - {finSemana:dd/MM/yyyy})")
                        .FontSize(11).SemiBold().FontColor(Colors.Grey.Darken2);
                    col.Item().PaddingTop(6).LineHorizontal(1).LineColor("#5c162e");
                });

                page.Content().PaddingTop(14).Column(col =>
                {
                    col.Item().Row(row =>
                    {
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Item().Text("Ventas Emitidas").FontSize(9).FontColor(Colors.Grey.Darken1);
                            c.Item().Text($"RD$ {totalBruto:N2}").FontSize(13).Bold().FontColor("#1f5138");
                        });
                        row.Spacing(10);
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Item().Text("Reembolsos y Anuladas").FontSize(9).FontColor(Colors.Grey.Darken1);
                            c.Item().Text($"RD$ {totalReb:N2}").FontSize(13).Bold().FontColor("#8f1d2c");
                        });
                        row.Spacing(10);
                        row.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2).Padding(10).Column(c =>
                        {
                            c.Item().Text("Venta Neta").FontSize(9).FontColor(Colors.Grey.Darken1);
                            c.Item().Text($"RD$ {totalNeto:N2}").FontSize(13).Bold().FontColor("#5c162e");
                        });
                    });

                    col.Item().PaddingTop(16).Text("Facturas Emitidas de la Semana").FontSize(12).Bold().FontColor("#5c162e");
                    col.Item().PaddingTop(6).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.ConstantColumn(85);
                            c.RelativeColumn(2);
                            c.RelativeColumn();
                            c.ConstantColumn(85);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Background("#262930").Padding(6).Text("NCF").FontColor(Colors.White).Bold();
                            h.Cell().Background("#262930").Padding(6).Text("Cliente").FontColor(Colors.White).Bold();
                            h.Cell().Background("#262930").Padding(6).Text("Pago").FontColor(Colors.White).Bold();
                            h.Cell().Background("#262930").Padding(6).AlignRight().Text("Total").FontColor(Colors.White).Bold();
                        });

                        foreach (var v in emitidas)
                        {
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(v.Ncf);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(v.ClienteNombre);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(v.FormaPago);
                            table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text($"RD$ {v.Total:N2}");
                        }
                    });
                });

                page.Footer().AlignRight().Text(x =>
                {
                    x.Span("Generado el ").FontSize(8).FontColor(Colors.Grey.Darken1);
                    x.Span($"{HoyRd():dd/MM/yyyy} — Página ").FontSize(8).FontColor(Colors.Grey.Darken1);
                    x.CurrentPageNumber().FontSize(8);
                });
            });
        }).GeneratePdf();

        var nombreArchivo = $"Reporte_Semanal_{inicioSemana:yyyyMMdd}_{finSemana:yyyyMMdd}.pdf";
        return (bytes, nombreArchivo);
    }
}