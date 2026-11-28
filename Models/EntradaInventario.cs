namespace Inventario.Models;

/// <summary>Una entrada de mercancía: encabezado con fecha y totales.</summary>
public class EntradaInventario
{
    public int Id { get; set; }

    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    public DateOnly Fecha { get; set; }

    /// <summary>true = los precios escritos ya incluían ITBIS.</summary>
    public bool PreciosIncluyenItbis { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Itbis { get; set; }
    public decimal Total { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    /// <summary>Se llena cuando la entrada se edita. Sirve para marcarla como "Editada" en el historial.</summary>
    public DateTime? ModificadoEn { get; set; }

    public List<EntradaLinea> Lineas { get; set; } = new();
}
