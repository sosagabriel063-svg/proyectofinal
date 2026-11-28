using Inventario.ViewModels;

namespace Inventario.Services;

public interface IEstadisticasService
{
    Task<EstadisticasIndexViewModel> ObtenerEstadisticasAsync(int empresaId, DateOnly? desde, DateOnly? hasta);
    Task<(byte[] PdfBytes, string NombreArchivo)> GenerarPdfSemanalAsync(int empresaId, DateOnly inicioSemana, DateOnly finSemana);
}