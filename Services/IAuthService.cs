using Inventario.Models;

namespace Inventario.Services;

public enum EstadoLogin { Exitoso, NoRegistrado, CredencialesInvalidas, Bloqueado }

public record ResultadoLogin(EstadoLogin Estado, Empresa? Empresa = null);

public interface IAuthService
{
    Task<ResultadoLogin> LoginAsync(string admin, string rnc);

    /// <summary>Devuelve null si el admin ya existe.</summary>
    Task<Empresa?> RegistrarAsync(string nombreEmpresa, string admin, string rnc);
}
