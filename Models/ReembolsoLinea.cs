namespace Inventario.Models;

public class ReembolsoLinea
{
    public int Id { get; set; }
    public int EmpresaId { get; set; }
    public int VentaId { get; set; }
    public Venta? Venta { get; set; }

    public int VentaLineaId { get; set; }
    public int EntradaLineaId { get; set; }

    public string Articulo { get; set; } = "";
    public string Lote { get; set; } = "";
    public decimal CantidadDevuelta { get; set; }
    public decimal SubtotalDevuelto { get; set; }
    public decimal ItbisDevuelto { get; set; }
    public decimal TotalDevuelto { get; set; }

    public string Motivo { get; set; } = "";
    public DateTime FechaHora { get; set; } = DateTime.UtcNow;
}