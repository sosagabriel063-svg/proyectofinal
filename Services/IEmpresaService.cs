using Inventario.Models;
using Inventario.ViewModels;

namespace Inventario.Services;

public interface IEmpresaService
{
    // Perfil
    Task<PerfilEmpresaViewModel?> ObtenerPerfilAsync(int empresaId);
    Task GuardarPerfilAsync(int empresaId, PerfilEmpresaViewModel perfil);

    // Secuencias de NCF
    Task<List<SecuenciaNcf>> ListarSecuenciasAsync(int empresaId);
    Task<(bool Exito, string? Error)> CrearSecuenciaAsync(int empresaId, SecuenciaNcfViewModel secuencia);
    Task<bool> CambiarEstadoSecuenciaAsync(int empresaId, int secuenciaId, bool activa);

    // Clientes
    Task<List<Cliente>> ListarClientesAsync(int empresaId);
    Task CrearClienteAsync(int empresaId, ClienteViewModel cliente);
    Task<bool> CambiarEstadoClienteAsync(int empresaId, int clienteId, bool activo);

    // Vendedores
    Task<List<Vendedor>> ListarVendedoresAsync(int empresaId);
    Task CrearVendedorAsync(int empresaId, VendedorViewModel vendedor);
    Task<bool> CambiarEstadoVendedorAsync(int empresaId, int vendedorId, bool activo);
}
