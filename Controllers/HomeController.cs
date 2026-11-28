using System.Globalization;
using System.IO;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Inventario.Services;
using Inventario.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Controllers;

[Authorize]
public partial class HomeController(IEmpresaService empresa) : Controller
{
    private static readonly HashSet<string> ExtensionesPermitidas = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".webp"
    };
    private const long MaxLogoBytes = 2 * 1024 * 1024;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorRegex();

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var perfil = await empresa.ObtenerPerfilAsync(ObtenerEmpresaId()) ?? new PerfilEmpresaViewModel();
        return View(perfil);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Personalizar(string colorPrimario, string colorFondo, IFormFile? logo)
    {
        var empresaId = ObtenerEmpresaId();
        var actual = await empresa.ObtenerPerfilAsync(empresaId);
        if (actual is null) return NotFound();

        if (!string.IsNullOrWhiteSpace(colorPrimario) && HexColorRegex().IsMatch(colorPrimario.Trim()))
            actual.ColorPrimario = colorPrimario.Trim();

        if (!string.IsNullOrWhiteSpace(colorFondo) && HexColorRegex().IsMatch(colorFondo.Trim()))
            actual.ColorFondo = colorFondo.Trim();

        if (logo is { Length: > 0 })
        {
            var ext = Path.GetExtension(logo.FileName);
            if (logo.Length <= MaxLogoBytes &&
                ExtensionesPermitidas.Contains(ext) &&
                logo.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            {
                var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "logos");
                Directory.CreateDirectory(carpeta);

                var nombreAleatorio = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
                var rutaCompleta = Path.Combine(carpeta, nombreAleatorio);

                await using var stream = new FileStream(rutaCompleta, FileMode.Create);
                await logo.CopyToAsync(stream);

                actual.LogoRuta = $"/uploads/logos/{nombreAleatorio}";
            }
        }

        await empresa.GuardarPerfilAsync(empresaId, actual);
        return RedirectToAction(nameof(Index));
    }

    private int ObtenerEmpresaId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
}