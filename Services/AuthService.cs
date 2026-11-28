using Inventario.Data;
using Inventario.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Services;

public class AuthService : IAuthService
{
    private const int MaxIntentos = 5;
    private static readonly TimeSpan Bloqueo = TimeSpan.FromMinutes(15);

    private readonly AppDbContext _db;
    private readonly IPasswordHasher<Empresa> _hasher;

    public AuthService(AppDbContext db, IPasswordHasher<Empresa> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    private static string Normalizar(string admin) => admin.Trim().ToLowerInvariant();

    public async Task<ResultadoLogin> LoginAsync(string admin, string rnc)
    {
        var nombre = Normalizar(admin);

        // EF Core genera una consulta parametrizada: no hay concatenación de SQL.
        var empresa = await _db.Empresas.FirstOrDefaultAsync(e => e.NombreAdmin == nombre);
        if (empresa is null)
            return new ResultadoLogin(EstadoLogin.NoRegistrado);

        if (empresa.BloqueadoHasta > DateTime.UtcNow)
            return new ResultadoLogin(EstadoLogin.Bloqueado);

        var resultado = _hasher.VerifyHashedPassword(empresa, empresa.RncHash, rnc);
        if (resultado == PasswordVerificationResult.Failed)
        {
            empresa.IntentosFallidos++;
            if (empresa.IntentosFallidos >= MaxIntentos)
            {
                empresa.BloqueadoHasta = DateTime.UtcNow.Add(Bloqueo);
                empresa.IntentosFallidos = 0;
            }
            await _db.SaveChangesAsync();
            return new ResultadoLogin(EstadoLogin.CredencialesInvalidas);
        }

        empresa.IntentosFallidos = 0;
        empresa.BloqueadoHasta = null;
        await _db.SaveChangesAsync();
        return new ResultadoLogin(EstadoLogin.Exitoso, empresa);
    }

    public async Task<Empresa?> RegistrarAsync(string nombreEmpresa, string admin, string rnc)
    {
        var nombre = Normalizar(admin);
        if (await _db.Empresas.AnyAsync(e => e.NombreAdmin == nombre))
            return null;

        var empresa = new Empresa
        {
            NombreEmpresa = nombreEmpresa.Trim(),
            NombreAdmin = nombre
        };
        empresa.RncHash = _hasher.HashPassword(empresa, rnc);

        _db.Empresas.Add(empresa);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Carrera: otro registro con el mismo admin entró entre la consulta y el guardado.
            return null;
        }
        return empresa;
    }
}
