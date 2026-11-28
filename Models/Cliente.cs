namespace Inventario.Models;

/// <summary>Cliente guardado. En una venta de contado también se puede usar "Consumidor final" sin elegir ninguno.</summary>
public class Cliente
{
    public int Id { get; set; }

    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    public string Nombre { get; set; } = "";
    public string? Telefono { get; set; }

    /// <summary>RNC (9 dígitos) o cédula (11). Es obligatorio solo para comprobantes que exigen RNC del cliente.</summary>
    public string? Documento { get; set; }

    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
