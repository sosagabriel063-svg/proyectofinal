namespace Inventario.Models;

/// <summary>
/// Una factura emitida. Guarda una COPIA de los datos de la empresa, el cliente y el vendedor del momento de la venta:
/// si luego cambian, las facturas anteriores no se alteran. Una factura no se edita: solo se anula.
/// </summary>
public class Venta
{
    public const string Emitida = "Emitida";
    public const string Anulada = "Anulada";

    public int Id { get; set; }

    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    /// <summary>Fecha y hora en UTC. En pantalla se muestra en hora de República Dominicana (UTC-4).</summary>
    public DateTime FechaHora { get; set; } = DateTime.UtcNow;

    // ---- Comprobante ----
    public int SecuenciaNcfId { get; set; }
    public string TipoNcf { get; set; } = "";
    public string DescripcionComprobante { get; set; } = "";
    public string Ncf { get; set; } = "";
    public DateOnly? NcfVence { get; set; }

    // ---- Copia del perfil de la empresa ----
    public string EmpresaNombre { get; set; } = "";
    public string? EmpresaTelefono { get; set; }
    public string? EmpresaUbicacion { get; set; }
    public string? EmpresaRnc { get; set; }
    public string? EmpresaEslogan { get; set; }

    // ---- Cliente y vendedor ----
    public int? ClienteId { get; set; }
    public string ClienteNombre { get; set; } = "Consumidor final";
    public string? ClienteDocumento { get; set; }

    public int VendedorId { get; set; }
    public string VendedorNombre { get; set; } = "";

    // ---- Pago y totales ----
    public string FormaPago { get; set; } = "Efectivo";
    public decimal Subtotal { get; set; }
    public decimal Itbis { get; set; }
    public decimal Total { get; set; }
    public decimal? EfectivoRecibido { get; set; }
    public decimal? Cambio { get; set; }

    // ---- Estado ----
    public string Estado { get; set; } = Emitida;
    public string? MotivoAnulacion { get; set; }
    public DateTime? AnuladaEn { get; set; }

    public List<VentaLinea> Lineas { get; set; } = new();
}

/// <summary>Un producto vendido dentro de una factura.</summary>
public class VentaLinea
{
    public int Id { get; set; }
    public int VentaId { get; set; }

    /// <summary>Línea de entrada (lote) de donde salió el producto. Sirve para devolver la existencia al anular.</summary>
    public int EntradaLineaId { get; set; }

    public string Descripcion { get; set; } = "";
    public string Lote { get; set; } = "";
    public decimal Cantidad { get; set; }

    /// <summary>Cantidad anulada o reembolsada de este producto en la factura.</summary>
    public decimal CantidadAnulada { get; set; }

    public decimal CantidadActiva => Cantidad - CantidadAnulada;

    public string? MotivoAnulacion { get; set; }
    public DateTime? AnuladaEn { get; set; }

    /// <summary>Precio por unidad con ITBIS incluido.</summary>
    public decimal PrecioUnitario { get; set; }

    public decimal TasaAplicada { get; set; }

    /// <summary>Valor de la línea sin ITBIS.</summary>
    public decimal Subtotal { get; set; }
    public decimal Itbis { get; set; }
    public decimal Total { get; set; }
}