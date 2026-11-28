namespace Inventario.Models;

/// <summary>Persona que aparece como vendedor en la factura.</summary>
public class Vendedor
{
    public int Id { get; set; }

    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;
}
