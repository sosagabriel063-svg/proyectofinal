using Inventario.Models;
using Inventario.ViewModels;

namespace Inventario.Services;

public record ResultadoBusqueda(
    int Id, string Emoji, string Articulo, string Lote, decimal Existencia,
    decimal PrecioVenta, bool PreciosIncluyenItbis, decimal Tasa, decimal PrecioFinal);

public record ResultadoVenta(bool Exito, List<string> Errores, int VentaId = 0);

public record ResultadoAnulacion(bool Exito, string? Error = null, bool NoEncontrada = false);

public interface IVentaService
{
    Task<List<ResultadoBusqueda>> BuscarAsync(int empresaId, string? texto);
    Task<ResultadoVenta> CobrarAsync(int empresaId, NuevaVentaViewModel m);
    Task<Venta?> ObtenerVentaAsync(int empresaId, int ventaId);
    Task<List<Venta>> ListarVentasAsync(int empresaId, int maximo = 30);
    Task<ResultadoAnulacion> AnularAsync(int empresaId, int ventaId, string motivo);
    Task<ResultadoAnulacion> ReembolsarLineaAsync(int empresaId, int ventaId, int ventaLineaId, decimal cantidad, string motivo);
}