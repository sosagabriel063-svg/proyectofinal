using Inventario.Data;
using Inventario.Models;
using Inventario.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Services;

public class InventarioService : IInventarioService
{
    private readonly AppDbContext _db;

    public InventarioService(AppDbContext db) => _db = db;

    public Task<List<Impuesto>> ListarImpuestosAsync(IEnumerable<int>? incluirIds = null)
    {
        var extra = (incluirIds ?? Array.Empty<int>()).Distinct().ToArray();
        return _db.Impuestos.AsNoTracking()
            .Where(i => i.Activo || extra.Contains(i.Id))
            .OrderByDescending(i => i.Tasa)
            .ToListAsync();
    }

    public Task<List<EntradaInventario>> ListarEntradasAsync(int empresaId, int maximo = 50) =>
        _db.Entradas.AsNoTracking()
            .Include(e => e.Lineas.OrderBy(l => l.Id))
            .Where(e => e.EmpresaId == empresaId)
            .OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id)
            .Take(maximo)
            .ToListAsync();

    public async Task<ResultadoEntrada> RegistrarEntradaAsync(int empresaId, RegistrarEntradaViewModel modelo)
    {
        var impuestos = await _db.Impuestos.AsNoTracking()
            .Where(i => i.Activo)
            .ToDictionaryAsync(i => i.Id);

        var (lineas, error) = ConstruirLineas(modelo, impuestos);
        if (lineas is null) return new ResultadoEntrada(false, error);

        var entrada = new EntradaInventario
        {
            EmpresaId = empresaId,
            Fecha = modelo.Fecha!.Value,
            PreciosIncluyenItbis = modelo.PreciosIncluyenItbis,
            Lineas = lineas
        };
        AplicarTotales(entrada, lineas);

        _db.Entradas.Add(entrada);
        await _db.SaveChangesAsync();

        return new ResultadoEntrada(true, null, entrada.Id, entrada.Total);
    }

    public async Task<RegistrarEntradaViewModel?> ObtenerParaEditarAsync(int empresaId, int entradaId)
    {
        var e = await _db.Entradas.AsNoTracking()
            .Include(x => x.Lineas.OrderBy(l => l.Id))
            .FirstOrDefaultAsync(x => x.Id == entradaId && x.EmpresaId == empresaId);

        if (e is null) return null;

        return new RegistrarEntradaViewModel
        {
            EntradaId = e.Id,
            Fecha = e.Fecha,
            PreciosIncluyenItbis = e.PreciosIncluyenItbis,
            Lineas = e.Lineas.Select(l => new LineaEntradaViewModel
            {
                Id = l.Id,
                Articulo = l.Articulo,
                Emoji = l.Emoji,
                Lote = l.Lote,
                Cantidad = l.Cantidad,
                PrecioUnitario = l.PrecioUnitario,
                PrecioVenta = l.PrecioVenta,
                ImpuestoId = l.ImpuestoId
            }).ToList()
        };
    }

    public async Task<ResultadoEntrada> ActualizarEntradaAsync(int empresaId, int entradaId, RegistrarEntradaViewModel modelo)
    {
        var entrada = await _db.Entradas
            .Include(e => e.Lineas)
            .FirstOrDefaultAsync(e => e.Id == entradaId && e.EmpresaId == empresaId);

        if (entrada is null)
            return new ResultadoEntrada(false, "La entrada no existe.", NoEncontrada: true);

        var usados = entrada.Lineas.Select(l => l.ImpuestoId).Distinct().ToArray();
        var impuestos = await _db.Impuestos.AsNoTracking()
            .Where(i => i.Activo || usados.Contains(i.Id))
            .ToDictionaryAsync(i => i.Id);

        var (calculadas, error) = ConstruirLineas(modelo, impuestos);
        if (calculadas is null) return new ResultadoEntrada(false, error);

        var existentes = entrada.Lineas.ToDictionary(l => l.Id);
        var conservadas = new HashSet<int>();

        for (var n = 0; n < calculadas.Count; n++)
        {
            var nueva = calculadas[n];

            if (modelo.Lineas[n].Id is int lineaId && existentes.TryGetValue(lineaId, out var actual))
            {
                var vendida = actual.Cantidad - actual.Existencia;
                if (nueva.Cantidad < vendida)
                    return new ResultadoEntrada(false,
                        $"Fila {n + 1}: de este lote ya se vendieron {vendida:0.###} unidades; la cantidad no puede ser menor.");

                actual.Articulo = nueva.Articulo;
                actual.Emoji = nueva.Emoji;
                actual.Lote = nueva.Lote;
                actual.Cantidad = nueva.Cantidad;
                actual.Existencia = nueva.Cantidad - vendida;
                actual.PrecioUnitario = nueva.PrecioUnitario;
                actual.PrecioVenta = nueva.PrecioVenta;
                actual.ImpuestoId = nueva.ImpuestoId;
                actual.TasaAplicada = nueva.TasaAplicada;
                actual.Subtotal = nueva.Subtotal;
                actual.Itbis = nueva.Itbis;
                actual.Total = nueva.Total;
                conservadas.Add(lineaId);
            }
            else
            {
                nueva.EntradaInventarioId = entrada.Id;
                _db.EntradaLineas.Add(nueva);
            }
        }

        foreach (var linea in existentes.Values.Where(l => !conservadas.Contains(l.Id)))
        {
            if (linea.Cantidad - linea.Existencia > 0)
                return new ResultadoEntrada(false,
                    $"No puedes quitar {linea.Articulo} (lote {linea.Lote}) porque ya tiene ventas.");
            _db.EntradaLineas.Remove(linea);
        }

        entrada.Fecha = modelo.Fecha!.Value;
        entrada.PreciosIncluyenItbis = modelo.PreciosIncluyenItbis;
        entrada.ModificadoEn = DateTime.UtcNow;
        AplicarTotales(entrada, calculadas);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ResultadoEntrada(false, "La existencia cambió mientras editabas (hubo una venta). Vuelve a abrir la entrada e inténtalo de nuevo.");
        }

        return new ResultadoEntrada(true, null, entrada.Id, entrada.Total);
    }

    public async Task<ResultadoEntrada> EliminarLineaAsync(int empresaId, int lineaId)
    {
        var entrada = await _db.Entradas
            .Include(e => e.Lineas)
            .FirstOrDefaultAsync(e => e.EmpresaId == empresaId && e.Lineas.Any(l => l.Id == lineaId));

        if (entrada is null)
            return new ResultadoEntrada(false, "El producto no existe.", NoEncontrada: true);

        var linea = entrada.Lineas.First(l => l.Id == lineaId);

        if (linea.Cantidad - linea.Existencia > 0)
            return new ResultadoEntrada(false,
                $"No puedes eliminar {linea.Articulo} (lote {linea.Lote}) porque tiene ventas activas.");

        entrada.Lineas.Remove(linea);
        _db.EntradaLineas.Remove(linea);

        if (entrada.Lineas.Count == 0)
        {
            _db.Entradas.Remove(entrada);
        }
        else
        {
            entrada.ModificadoEn = DateTime.UtcNow;
            AplicarTotales(entrada, entrada.Lineas.ToList());
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return new ResultadoEntrada(false,
                $"No se puede eliminar {linea.Articulo} (lote {linea.Lote}) porque aparece en facturas registradas (incluso anuladas).");
        }

        return new ResultadoEntrada(true, null, entrada.Id, entrada.Total);
    }

    // ---------- Cálculo ----------

    private static (List<EntradaLinea>? Lineas, string? Error) ConstruirLineas(
        RegistrarEntradaViewModel modelo, Dictionary<int, Impuesto> impuestos)
    {
        var lineas = new List<EntradaLinea>();

        for (var n = 0; n < modelo.Lineas.Count; n++)
        {
            var l = modelo.Lineas[n];

            if (!impuestos.TryGetValue(l.ImpuestoId, out var impuesto))
                return (null, $"Fila {n + 1}: el impuesto seleccionado no es válido.");

            var (subtotal, itbis, total) = Calcular(l.Cantidad, l.PrecioUnitario, impuesto.Tasa, modelo.PreciosIncluyenItbis);

            lineas.Add(new EntradaLinea
            {
                Articulo = l.Articulo.Trim(),
                Emoji = EmojiProductos.EsEmojiValido(l.Emoji) ? l.Emoji.Trim() : EmojiProductos.Sugerir(l.Articulo),
                Lote = l.Lote.Trim().ToUpperInvariant(),
                Cantidad = l.Cantidad,
                Existencia = l.Cantidad,
                PrecioUnitario = l.PrecioUnitario,
                PrecioVenta = l.PrecioVenta,
                ImpuestoId = impuesto.Id,
                TasaAplicada = impuesto.Tasa,
                Subtotal = subtotal,
                Itbis = itbis,
                Total = total
            });
        }
        return (lineas, null);
    }

    private static void AplicarTotales(EntradaInventario entrada, List<EntradaLinea> lineas)
    {
        entrada.Subtotal = lineas.Sum(x => x.Subtotal);
        entrada.Itbis = lineas.Sum(x => x.Itbis);
        entrada.Total = lineas.Sum(x => x.Total);
    }

    public static (decimal Subtotal, decimal Itbis, decimal Total) Calcular(
        decimal cantidad, decimal precioUnitario, decimal tasa, bool precioIncluyeItbis)
    {
        var bruto = Redondear(cantidad * precioUnitario);

        if (precioIncluyeItbis)
        {
            var subtotal = Redondear(bruto / (1 + tasa));
            return (subtotal, bruto - subtotal, bruto);
        }
        else
        {
            var itbis = Redondear(bruto * tasa);
            return (bruto, itbis, bruto + itbis);
        }
    }

    private static decimal Redondear(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);
}