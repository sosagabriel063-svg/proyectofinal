namespace Inventario.Models;

/// <summary>Un rango de NCF autorizado por la DGII para un tipo de comprobante (por ejemplo B02 del 1 al 500).</summary>
public class SecuenciaNcf
{
    public int Id { get; set; }

    public int EmpresaId { get; set; }
    public Empresa? Empresa { get; set; }

    /// <summary>Tipo de comprobante: B01 (crédito fiscal), B02 (consumo), etc.</summary>
    public string Tipo { get; set; } = "";

    public string Descripcion { get; set; } = "";

    public long Desde { get; set; }
    public long Hasta { get; set; }

    /// <summary>Próximo número que se usará. Empieza en Desde.</summary>
    public long Siguiente { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    /// <summary>true = al emitir con esta secuencia, el cliente debe tener RNC.</summary>
    public bool ExigeRncCliente { get; set; }

    public bool Activa { get; set; } = true;
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    // Calculados (no se guardan en la base de datos)
    public long Disponibles => Siguiente > Hasta ? 0 : Hasta - Siguiente + 1;

    public string Estado(DateOnly hoy) =>
        !Activa ? "Inactiva"
        : FechaVencimiento is { } v && v < hoy ? "Vencida"
        : Siguiente > Hasta ? "Agotada"
        : "Vigente";
}
