namespace Inventario.ViewModels;

public class EstadisticasIndexViewModel
{
    public DateOnly Desde { get; set; }
    public DateOnly Hasta { get; set; }

    public decimal TotalVentasEmitidas { get; set; }
    public decimal TotalReembolsos { get; set; }
    public decimal VentaNeta { get; set; }
    public int FacturasEmitidas { get; set; }
    public int FacturasAnuladas { get; set; }
    public int ReembolsosIndividuales { get; set; }

    public List<RankingProductoDto> TopMasVendidos { get; set; } = new();
    public List<RankingProductoDto> BajadasMargenYLentaSalida { get; set; } = new();
    public List<MesEstadisticaDto> Meses { get; set; } = new();
    public List<SerieDiariaDto> SerieDiaria { get; set; } = new();
}

public class RankingProductoDto
{
    public string Articulo { get; set; } = "";
    public string Emoji { get; set; } = "📦";
    public decimal UnidadesVendidas { get; set; }
    public decimal IngresoBruto { get; set; }
    public decimal CostoEstimado { get; set; }
    public decimal MargenNeto { get; set; }
    public decimal MargenPorcentaje { get; set; }
}

public class MesEstadisticaDto
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public string EtiquetaMes { get; set; } = "";
    public decimal VentasEmitidas { get; set; }
    public decimal Reembolsos { get; set; }
    public decimal VentaNeta { get; set; }
    public List<SemanaEstadisticaDto> Semanas { get; set; } = new();
}

public class SemanaEstadisticaDto
{
    public int NumeroSemana { get; set; }
    public DateOnly Inicio { get; set; }
    public DateOnly Fin { get; set; }
    public bool EsSemanaActual { get; set; }
    public string EtiquetaRango { get; set; } = "";
    public decimal VentasEmitidas { get; set; }
    public decimal Reembolsos { get; set; }
    public decimal VentaNeta { get; set; }
    public int CantidadFacturas { get; set; }
}

public class SerieDiariaDto
{
    public string Fecha { get; set; } = "";
    public decimal Ventas { get; set; }
    public decimal Reembolsos { get; set; }
    public decimal Neta { get; set; }
}