namespace Inventario.Models;

/// <summary>Tipo de impuesto (ITBIS 18%, ITBIS 16%, Exento...). Las tasas viven en la base de datos, no en el código.</summary>
public class Impuesto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";

    /// <summary>0.18 = 18%.</summary>
    public decimal Tasa { get; set; }

    public bool Activo { get; set; } = true;
}
