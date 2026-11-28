using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

/// <summary>Solo se recibe QUÉ lote y CUÁNTO: nombre, precio e ITBIS los pone el servidor.</summary>
public class LineaVentaViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Hay un producto no válido en la venta.")]
    public int EntradaLineaId { get; set; }

    [Range(typeof(decimal), "0.001", "1000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }
}

public class NuevaVentaViewModel
{
    /// <summary>Vacío = Consumidor final.</summary>
    public int? ClienteId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un vendedor.")]
    public int VendedorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Selecciona un comprobante (NCF).")]
    public int SecuenciaId { get; set; }

    [Required(ErrorMessage = "Selecciona la forma de pago.")]
    [RegularExpression("^(Efectivo|Tarjeta|Transferencia)$", ErrorMessage = "La forma de pago no es válida.")]
    public string FormaPago { get; set; } = "";

    [Range(typeof(decimal), "0", "1000000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "El efectivo recibido no es válido.")]
    public decimal? EfectivoRecibido { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos un producto.")]
    [MaxLength(100, ErrorMessage = "Máximo 100 productos por factura.")]
    public List<LineaVentaViewModel> Lineas { get; set; } = new();
}
