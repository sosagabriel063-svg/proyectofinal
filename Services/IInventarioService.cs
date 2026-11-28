using Inventario.Models;
using Inventario.ViewModels;

namespace Inventario.Services;

public record ResultadoEntrada(bool Exito, string? Error = null, int EntradaId = 0, decimal Total = 0, bool NoEncontrada = false);

public interface IInventarioService
{
    Task<List<Impuesto>> ListarImpuestosAsync(IEnumerable<int>? incluirIds = null);
    Task<List<EntradaInventario>> ListarEntradasAsync(int empresaId, int maximo = 50);
    Task<ResultadoEntrada> RegistrarEntradaAsync(int empresaId, RegistrarEntradaViewModel modelo);
    Task<RegistrarEntradaViewModel?> ObtenerParaEditarAsync(int empresaId, int entradaId);
    Task<ResultadoEntrada> ActualizarEntradaAsync(int empresaId, int entradaId, RegistrarEntradaViewModel modelo);
    Task<ResultadoEntrada> EliminarLineaAsync(int empresaId, int lineaId);
}