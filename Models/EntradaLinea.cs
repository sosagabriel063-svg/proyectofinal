namespace Inventario.Models;

/// <summary>Un artículo dentro de una entrada.</summary>
public class EntradaLinea
{
    public int Id { get; set; }
    public int EntradaInventarioId { get; set; }

    public string Articulo { get; set; } = "";
    public string Emoji { get; set; } = "📦";
    public string Lote { get; set; } = "";
    public decimal Cantidad { get; set; }

    /// <summary>Costo por unidad tal como se escribió (con o sin ITBIS, según la entrada).</summary>
    public decimal PrecioUnitario { get; set; }

    /// <summary>Precio de venta por unidad, tal como se escribió (con o sin ITBIS, según la entrada). 0 = todavía no definido.</summary>
    public decimal PrecioVenta { get; set; }

    /// <summary>Unidades que quedan por vender de este lote. Baja con cada venta y sube al anular una factura.</summary>
    public decimal Existencia { get; set; }

    public int ImpuestoId { get; set; }

    /// <summary>Copia de la tasa vigente el día del registro: si la tasa cambia después, esta línea conserva la suya.</summary>
    public decimal TasaAplicada { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Itbis { get; set; }
    public decimal Total { get; set; }
}
