using System.Globalization;
using System.Text.RegularExpressions;
using Inventario.Data;
using Inventario.Models;
using Inventario.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Services;

public class VentaService(AppDbContext db) : IVentaService
{
    private static readonly string[] FormasPago = ["Efectivo", "Tarjeta", "Transferencia"];
    private static readonly Regex TokenBusquedaRegex = new(@"[\p{L}\p{N}]+", RegexOptions.Compiled);

    private static DateOnly HoyRd() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4)); // hora de República Dominicana
    private static decimal Redondear(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
    private static string Num(decimal v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    private static ResultadoVenta Fallo(string mensaje) => new(false, [mensaje]);

    // ---------- Búsqueda ----------
    public async Task<List<ResultadoBusqueda>> BuscarAsync(int empresaId, string? texto)
    {
        texto = texto?.Trim();
        if (string.IsNullOrEmpty(texto)) return [];
        if (texto.Length > 60) texto = texto[..60];

        var consulta = db.Entradas.AsNoTracking()
            .Where(e => e.EmpresaId == empresaId)
            .SelectMany(e => e.Lineas, (e, l) => new { e.Fecha, e.PreciosIncluyenItbis, Linea = l });

        if (EmojiProductos.EsEmojiValido(texto))
        {
            var emoji = texto;
            consulta = consulta.Where(x => x.Linea.Emoji == emoji);
        }
        else
        {
            var palabras = TokenBusquedaRegex.Matches(texto)
                .Select(m => m.Value)
                .Where(p => p.Length <= 30)
                .Take(5)
                .ToList();
            if (palabras.Count == 0) return [];

            foreach (var p in palabras)
            {
                var palabra = p;
                consulta = consulta.Where(x => x.Linea.Articulo.Contains(palabra) || x.Linea.Lote.Contains(palabra));
            }
        }

        var filas = await consulta
            .Join(db.Impuestos, x => x.Linea.ImpuestoId, i => i.Id,
                  (x, i) => new { x.Fecha, x.PreciosIncluyenItbis, x.Linea, i.Tasa })
            .OrderBy(x => x.Linea.Articulo).ThenBy(x => x.Fecha).ThenBy(x => x.Linea.Id)
            .Take(25)
            .ToListAsync();

        return [.. filas.Select(x => new ResultadoBusqueda(
            x.Linea.Id, x.Linea.Emoji, x.Linea.Articulo, x.Linea.Lote, x.Linea.Existencia,
            x.Linea.PrecioVenta, x.PreciosIncluyenItbis, x.Tasa,
            x.PreciosIncluyenItbis ? x.Linea.PrecioVenta : Redondear(x.Linea.PrecioVenta * (1 + x.Tasa))))];
    }

    // ---------- Cobrar ----------
    public async Task<ResultadoVenta> CobrarAsync(int empresaId, NuevaVentaViewModel m)
    {
        var errores = new List<string>();

        var empresa = await db.Empresas.AsNoTracking().FirstOrDefaultAsync(e => e.Id == empresaId);
        if (empresa is null) return Fallo("La empresa no existe.");
        if (string.IsNullOrWhiteSpace(empresa.Telefono) || string.IsNullOrWhiteSpace(empresa.Ubicacion))
            return Fallo("Completa el perfil de la empresa (teléfono y ubicación) antes de facturar.");

        var vendedor = await db.Vendedores.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == m.VendedorId && v.EmpresaId == empresaId && v.Activo);
        if (vendedor is null) errores.Add("Selecciona un vendedor válido.");

        Cliente? cliente = null;
        if (m.ClienteId is int clienteId)
        {
            cliente = await db.Clientes.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == clienteId && c.EmpresaId == empresaId && c.Activo);
            if (cliente is null) errores.Add("El cliente seleccionado no es válido.");
        }

        var secuencia = await db.Secuencias.FirstOrDefaultAsync(s => s.Id == m.SecuenciaId && s.EmpresaId == empresaId);
        if (secuencia is null || secuencia.Estado(HoyRd()) != "Vigente")
            errores.Add("Selecciona un comprobante (NCF) vigente con números disponibles.");
        else if (secuencia.ExigeRncCliente && string.IsNullOrWhiteSpace(cliente?.Documento))
            errores.Add($"El comprobante {secuencia.Tipo} exige un cliente con RNC o cédula.");

        var pedidas = m.Lineas
            .GroupBy(l => l.EntradaLineaId)
            .Select(g => new { Id = g.Key, Cantidad = g.Sum(x => x.Cantidad) })
            .ToList();
        var ids = pedidas.ConvertAll(p => p.Id);

        var datos = await db.Entradas
            .Where(e => e.EmpresaId == empresaId)
            .SelectMany(e => e.Lineas, (e, l) => new { Linea = l, e.PreciosIncluyenItbis })
            .Where(x => ids.Contains(x.Linea.Id))
            .Join(db.Impuestos, x => x.Linea.ImpuestoId, i => i.Id,
                  (x, i) => new { x.Linea, x.PreciosIncluyenItbis, i.Tasa })
            .ToListAsync();
        var porId = datos.ToDictionary(d => d.Linea.Id);

        var lineasVenta = new List<VentaLinea>();
        foreach (var p in pedidas)
        {
            if (!porId.TryGetValue(p.Id, out var d))
            {
                errores.Add("Uno de los productos ya no existe.");
                continue;
            }

            var l = d.Linea;
            var nombre = $"{l.Articulo} (lote {l.Lote})";

            if (l.PrecioVenta <= 0)
            {
                errores.Add($"{nombre} no tiene precio de venta. Edita la entrada para ponérselo.");
                continue;
            }
            if (p.Cantidad > l.Existencia)
            {
                errores.Add($"{nombre}: solo quedan {Num(l.Existencia)} y pediste {Num(p.Cantidad)}.");
                continue;
            }

            var (subtotal, itbis, total) = InventarioService.Calcular(p.Cantidad, l.PrecioVenta, d.Tasa, d.PreciosIncluyenItbis);

            lineasVenta.Add(new VentaLinea
            {
                EntradaLineaId = l.Id,
                Descripcion = l.Articulo,
                Lote = l.Lote,
                Cantidad = p.Cantidad,
                PrecioUnitario = Redondear(total / p.Cantidad),
                TasaAplicada = d.Tasa,
                Subtotal = subtotal,
                Itbis = itbis,
                Total = total
            });

            l.Existencia -= p.Cantidad;
        }

        if (!FormasPago.Contains(m.FormaPago)) errores.Add("Selecciona una forma de pago válida.");
        if (errores.Count > 0) return new ResultadoVenta(false, errores);

        var sumaSubtotal = lineasVenta.Sum(x => x.Subtotal);
        var sumaItbis = lineasVenta.Sum(x => x.Itbis);
        var sumaTotal = lineasVenta.Sum(x => x.Total);

        decimal? recibido = null;
        decimal? cambio = null;
        if (m.FormaPago == "Efectivo")
        {
            if (m.EfectivoRecibido is not decimal r || r < sumaTotal)
                return Fallo("El efectivo recibido no cubre el total a pagar.");
            recibido = r;
            cambio = r - sumaTotal;
        }

        var ncf = $"{secuencia!.Tipo}{secuencia.Siguiente:D8}";
        secuencia.Siguiente++;

        var venta = new Venta
        {
            EmpresaId = empresaId,
            FechaHora = DateTime.UtcNow,
            SecuenciaNcfId = secuencia.Id,
            TipoNcf = secuencia.Tipo,
            DescripcionComprobante = secuencia.Descripcion,
            Ncf = ncf,
            NcfVence = secuencia.FechaVencimiento,
            EmpresaNombre = empresa.NombreEmpresa,
            EmpresaTelefono = empresa.Telefono,
            EmpresaUbicacion = empresa.Ubicacion,
            EmpresaRnc = empresa.RncEmpresa,
            EmpresaEslogan = empresa.Eslogan,
            ClienteId = cliente?.Id,
            ClienteNombre = cliente?.Nombre ?? "Consumidor final",
            ClienteDocumento = cliente?.Documento,
            VendedorId = vendedor!.Id,
            VendedorNombre = vendedor.Nombre,
            FormaPago = m.FormaPago,
            Subtotal = sumaSubtotal,
            Itbis = sumaItbis,
            Total = sumaTotal,
            EfectivoRecibido = recibido,
            Cambio = cambio,
            Estado = Venta.Emitida,
            Lineas = lineasVenta
        };

        db.Ventas.Add(venta);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Fallo("Otra venta cambió la existencia o la numeración al mismo tiempo. Revisa el carrito e inténtalo de nuevo.");
        }
        catch (DbUpdateException)
        {
            return Fallo("No se pudo guardar la factura. Inténtalo de nuevo.");
        }

        return new ResultadoVenta(true, [], venta.Id);
    }

    // ---------- Consultas ----------
    public Task<Venta?> ObtenerVentaAsync(int empresaId, int ventaId) =>
        db.Ventas.AsNoTracking()
            .Include(v => v.Lineas.OrderBy(l => l.Id))
            .FirstOrDefaultAsync(v => v.Id == ventaId && v.EmpresaId == empresaId);

    public Task<List<Venta>> ListarVentasAsync(int empresaId, int maximo = 30) =>
        db.Ventas.AsNoTracking()
            .Include(v => v.Lineas.OrderBy(l => l.Id))
            .Where(v => v.EmpresaId == empresaId)
            .OrderByDescending(v => v.Id)
            .Take(maximo)
            .ToListAsync();

    // ---------- Anular ----------
    public async Task<ResultadoAnulacion> AnularAsync(int empresaId, int ventaId, string motivo)
    {
        var venta = await db.Ventas
            .Include(v => v.Lineas)
            .FirstOrDefaultAsync(v => v.Id == ventaId && v.EmpresaId == empresaId);

        if (venta is null) return new ResultadoAnulacion(false, NoEncontrada: true);
        if (venta.Estado == Venta.Anulada) return new ResultadoAnulacion(false, "La factura ya está anulada.");

        int[] ids = [.. venta.Lineas.Select(l => l.EntradaLineaId)];
        var lotes = await db.EntradaLineas.Where(l => ids.Contains(l.Id)).ToDictionaryAsync(l => l.Id);
        foreach (var linea in venta.Lineas)
        {
            if (lotes.TryGetValue(linea.EntradaLineaId, out var lote))
                lote.Existencia += linea.Cantidad;
        }

        venta.Estado = Venta.Anulada;
        venta.MotivoAnulacion = motivo.Trim();
        venta.AnuladaEn = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ResultadoAnulacion(false, "La existencia cambió mientras anulabas. Inténtalo de nuevo.");
        }

        return new ResultadoAnulacion(true);
    }

    // ---------- Reembolsar producto individual ----------
    public async Task<ResultadoAnulacion> ReembolsarLineaAsync(int empresaId, int ventaId, int ventaLineaId, decimal cantidad, string motivo)
    {
        if (cantidad <= 0) return new ResultadoAnulacion(false, "La cantidad a devolver debe ser mayor que cero.");

        var venta = await db.Ventas
            .Include(v => v.Lineas)
            .FirstOrDefaultAsync(v => v.Id == ventaId && v.EmpresaId == empresaId);

        if (venta is null) return new ResultadoAnulacion(false, NoEncontrada: true);
        if (venta.Estado == Venta.Anulada) return new ResultadoAnulacion(false, "La factura ya está anulada por completo.");

        var linea = venta.Lineas.FirstOrDefault(l => l.Id == ventaLineaId);
        if (linea is null) return new ResultadoAnulacion(false, "El producto no pertenece a esta factura.");

        var disponibleParaDevolver = linea.Cantidad - linea.CantidadAnulada;
        if (cantidad > disponibleParaDevolver)
            return new ResultadoAnulacion(false, $"Solo puedes devolver hasta {Num(disponibleParaDevolver)} unidades de {linea.Descripcion}.");

        var lote = await db.EntradaLineas.FirstOrDefaultAsync(l => l.Id == linea.EntradaLineaId);
        if (lote is not null)
        {
            lote.Existencia += cantidad;
        }

        var proporcion = cantidad / linea.Cantidad;
        var subDev = Redondear(linea.Subtotal * proporcion);
        var itbisDev = Redondear(linea.Itbis * proporcion);
        var totalDev = Redondear(linea.Total * proporcion);

        linea.CantidadAnulada += cantidad;
        linea.MotivoAnulacion = motivo.Trim();
        linea.AnuladaEn = DateTime.UtcNow;

        venta.Subtotal = Math.Max(0m, Redondear(venta.Subtotal - subDev));
        venta.Itbis = Math.Max(0m, Redondear(venta.Itbis - itbisDev));
        venta.Total = Math.Max(0m, Redondear(venta.Total - totalDev));

        db.ReembolsoLineas.Add(new ReembolsoLinea
        {
            EmpresaId = empresaId,
            VentaId = venta.Id,
            VentaLineaId = linea.Id,
            EntradaLineaId = linea.EntradaLineaId,
            Articulo = linea.Descripcion,
            Lote = linea.Lote,
            CantidadDevuelta = cantidad,
            SubtotalDevuelto = subDev,
            ItbisDevuelto = itbisDev,
            TotalDevuelto = totalDev,
            Motivo = motivo.Trim(),
            FechaHora = DateTime.UtcNow
        });

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return new ResultadoAnulacion(false, "La existencia cambió mientras procesabas el reembolso. Inténtalo de nuevo.");
        }

        return new ResultadoAnulacion(true);
    }
}