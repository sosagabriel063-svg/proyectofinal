using Inventario.Data;
using Inventario.Models;
using Inventario.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace Inventario.Services;

public class EmpresaService : IEmpresaService
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public EmpresaService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    // ---------- Perfil ----------
    public async Task<PerfilEmpresaViewModel?> ObtenerPerfilAsync(int empresaId)
    {
        var e = await _db.Empresas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == empresaId);
        if (e is null) return null;

        return new PerfilEmpresaViewModel
        {
            NombreEmpresa = e.NombreEmpresa,
            Telefono = e.Telefono ?? "",
            Ubicacion = e.Ubicacion ?? "",
            Rnc = e.RncEmpresa,
            Eslogan = e.Eslogan,
            ColorPrimario = string.IsNullOrWhiteSpace(e.ColorPrimario) ? "#ad405b" : e.ColorPrimario,
            ColorFondo = string.IsNullOrWhiteSpace(e.ColorFondo) ? "#6d3a46" : e.ColorFondo,
            LogoRuta = e.LogoRuta
        };
    }

    public async Task GuardarPerfilAsync(int empresaId, PerfilEmpresaViewModel perfil)
    {
        var e = await _db.Empresas.FirstAsync(x => x.Id == empresaId);

        e.Telefono = perfil.Telefono?.Trim() ?? "";
        e.Ubicacion = perfil.Ubicacion?.Trim() ?? "";
        e.RncEmpresa = string.IsNullOrWhiteSpace(perfil.Rnc) ? null : perfil.Rnc.Trim();
        e.Eslogan = string.IsNullOrWhiteSpace(perfil.Eslogan) ? null : perfil.Eslogan.Trim();
        e.ColorPrimario = string.IsNullOrWhiteSpace(perfil.ColorPrimario) ? "#ad405b" : perfil.ColorPrimario.Trim();
        e.ColorFondo = string.IsNullOrWhiteSpace(perfil.ColorFondo) ? "#6d3a46" : perfil.ColorFondo.Trim();

        if (perfil.Logo is { Length: > 0 })
        {
            var ext = Path.GetExtension(perfil.Logo.FileName).ToLowerInvariant();
            string[] permitidas = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

            if (permitidas.Contains(ext))
            {
                var carpeta = Path.Combine(_env.WebRootPath, "uploads", "logos");
                Directory.CreateDirectory(carpeta);

                if (!string.IsNullOrWhiteSpace(e.LogoRuta))
                {
                    var rutaAnterior = Path.Combine(_env.WebRootPath, e.LogoRuta.TrimStart('/'));
                    if (File.Exists(rutaAnterior)) File.Delete(rutaAnterior);
                }

                var nombreArchivo = $"logo_{empresaId}_{Guid.NewGuid():N}{ext}";
                var rutaFisica = Path.Combine(carpeta, nombreArchivo);

                await using var stream = new FileStream(rutaFisica, FileMode.Create);
                await perfil.Logo.CopyToAsync(stream);

                e.LogoRuta = $"/uploads/logos/{nombreArchivo}";
            }
        }

        await _db.SaveChangesAsync();
    }

    // ---------- Secuencias de NCF ----------
    public Task<List<SecuenciaNcf>> ListarSecuenciasAsync(int empresaId) =>
        _db.Secuencias.AsNoTracking()
            .Where(s => s.EmpresaId == empresaId)
            .OrderBy(s => s.Tipo).ThenBy(s => s.Desde)
            .ToListAsync();

    public async Task<(bool Exito, string? Error)> CrearSecuenciaAsync(int empresaId, SecuenciaNcfViewModel s)
    {
        var tipo = s.Tipo.Trim().ToUpperInvariant();
        var desde = s.Desde!.Value;
        var hasta = s.Hasta!.Value;

        var cruce = await _db.Secuencias.AsNoTracking()
            .FirstOrDefaultAsync(x => x.EmpresaId == empresaId && x.Tipo == tipo && x.Desde <= hasta && x.Hasta >= desde);

        if (cruce is not null)
            return (false, $"Ese rango se cruza con la secuencia {cruce.Tipo} del {cruce.Desde} al {cruce.Hasta}.");

        _db.Secuencias.Add(new SecuenciaNcf
        {
            EmpresaId = empresaId,
            Tipo = tipo,
            Descripcion = s.Descripcion.Trim(),
            Desde = desde,
            Hasta = hasta,
            Siguiente = desde,
            FechaVencimiento = s.FechaVencimiento,
            ExigeRncCliente = s.ExigeRncCliente,
            Activa = true
        });

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return (false, "No se pudo guardar la secuencia. Revisa que no esté repetida.");
        }
        return (true, null);
    }

    public async Task<bool> CambiarEstadoSecuenciaAsync(int empresaId, int secuenciaId, bool activa)
    {
        var s = await _db.Secuencias.FirstOrDefaultAsync(x => x.Id == secuenciaId && x.EmpresaId == empresaId);
        if (s is null) return false;

        s.Activa = activa;
        await _db.SaveChangesAsync();
        return true;
    }

    // ---------- Clientes ----------
    public Task<List<Cliente>> ListarClientesAsync(int empresaId) =>
        _db.Clientes.AsNoTracking()
            .Where(c => c.EmpresaId == empresaId)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

    public async Task CrearClienteAsync(int empresaId, ClienteViewModel c)
    {
        _db.Clientes.Add(new Cliente
        {
            EmpresaId = empresaId,
            Nombre = c.Nombre.Trim(),
            Telefono = string.IsNullOrWhiteSpace(c.Telefono) ? null : c.Telefono.Trim(),
            Documento = string.IsNullOrWhiteSpace(c.Documento) ? null : c.Documento.Trim(),
            Activo = true
        });
        await _db.SaveChangesAsync();
    }

    public async Task<bool> CambiarEstadoClienteAsync(int empresaId, int clienteId, bool activo)
    {
        var c = await _db.Clientes.FirstOrDefaultAsync(x => x.Id == clienteId && x.EmpresaId == empresaId);
        if (c is null) return false;

        c.Activo = activo;
        await _db.SaveChangesAsync();
        return true;
    }

    // ---------- Vendedores ----------
    public Task<List<Vendedor>> ListarVendedoresAsync(int empresaId) =>
        _db.Vendedores.AsNoTracking()
            .Where(v => v.EmpresaId == empresaId)
            .OrderBy(v => v.Nombre)
            .ToListAsync();

    public async Task CrearVendedorAsync(int empresaId, VendedorViewModel v)
    {
        _db.Vendedores.Add(new Vendedor { EmpresaId = empresaId, Nombre = v.Nombre.Trim(), Activo = true });
        await _db.SaveChangesAsync();
    }

    public async Task<bool> CambiarEstadoVendedorAsync(int empresaId, int vendedorId, bool activo)
    {
        var v = await _db.Vendedores.FirstOrDefaultAsync(x => x.Id == vendedorId && x.EmpresaId == empresaId);
        if (v is null) return false;

        v.Activo = activo;
        await _db.SaveChangesAsync();
        return true;
    }
}