using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Inventario.Services;
using Inventario.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Inventario.Controllers;

[Authorize]
public class ProductosController : Controller
{
    private readonly IInventarioService _inventario;
    private readonly IEmojiService _emoji;

    public ProductosController(IInventarioService inventario, IEmojiService emoji)
    {
        _inventario = inventario;
        _emoji = emoji;
    }

    // ---------- Registrar (formulario + historial) ----------
    [HttpGet]
    public async Task<IActionResult> Registrar()
    {
        var impuestos = await _inventario.ListarImpuestosAsync();

        var modelo = new RegistrarEntradaViewModel
        {
            Fecha = RegistrarEntradaViewModel.Hoy(),
            ImpuestosDisponibles = impuestos,
            Lineas = { new LineaEntradaViewModel { ImpuestoId = impuestos.Select(i => i.Id).FirstOrDefault() } }
        };
        modelo.Historial = await _inventario.ListarEntradasAsync(ObtenerEmpresaId());
        return View(modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Registrar(RegistrarEntradaViewModel modelo)
    {
        var empresaId = ObtenerEmpresaId();
        modelo.EntradaId = null;
        modelo.ImpuestosDisponibles = await _inventario.ListarImpuestosAsync();

        if (!ModelState.IsValid)
        {
            modelo.Errores = ErroresLegibles();
            modelo.Historial = await _inventario.ListarEntradasAsync(empresaId);
            return View(modelo);
        }

        var resultado = await _inventario.RegistrarEntradaAsync(empresaId, modelo);
        if (!resultado.Exito)
        {
            modelo.Errores.Add(resultado.Error ?? "No se pudo guardar la entrada.");
            modelo.Historial = await _inventario.ListarEntradasAsync(empresaId);
            return View(modelo);
        }

        TempData["Exito"] = "Entrada guardada. Total: RD$ " + resultado.Total.ToString("N2", CultureInfo.InvariantCulture);
        return RedirectToAction(nameof(Registrar));
    }

    // ---------- Editar una entrada del historial ----------
    [HttpGet]
    public async Task<IActionResult> Editar(int id)
    {
        var modelo = await _inventario.ObtenerParaEditarAsync(ObtenerEmpresaId(), id);
        if (modelo is null) return NotFound();

        modelo.ImpuestosDisponibles = await _inventario.ListarImpuestosAsync(modelo.Lineas.Select(l => l.ImpuestoId));
        return View("Registrar", modelo);
    }

    [HttpPost]
    public async Task<IActionResult> Editar(int id, RegistrarEntradaViewModel modelo)
    {
        modelo.EntradaId = id;
        modelo.ImpuestosDisponibles = await _inventario.ListarImpuestosAsync(modelo.Lineas.Select(l => l.ImpuestoId));

        if (!ModelState.IsValid)
        {
            modelo.Errores = ErroresLegibles();
            return View("Registrar", modelo);
        }

        var resultado = await _inventario.ActualizarEntradaAsync(ObtenerEmpresaId(), id, modelo);
        if (resultado.NoEncontrada) return NotFound();
        if (!resultado.Exito)
        {
            modelo.Errores.Add(resultado.Error ?? "No se pudieron guardar los cambios.");
            return View("Registrar", modelo);
        }

        TempData["Exito"] = $"Entrada #{id} actualizada. Total: RD$ " + resultado.Total.ToString("N2", CultureInfo.InvariantCulture);
        return RedirectToAction(nameof(Registrar));
    }

    // ---------- Eliminar un producto del historial ----------
    [HttpPost]
    public async Task<IActionResult> EliminarLinea(int id)
    {
        var resultado = await _inventario.EliminarLineaAsync(ObtenerEmpresaId(), id);
        if (resultado.NoEncontrada) return NotFound();

        if (!resultado.Exito)
            TempData["Error"] = resultado.Error ?? "No se pudo eliminar el producto.";
        else
            TempData["Exito"] = "Producto eliminado.";

        return RedirectToAction(nameof(Registrar));
    }

    // ---------- Emoji (lo llama el JavaScript mientras escribes el nombre) ----------
    [HttpGet, EnableRateLimiting("emoji")]
    public async Task<IActionResult> Emoji(string? nombre, CancellationToken ct)
    {
        var emoji = await _emoji.SugerirAsync(nombre, ct);
        return Json(new { emoji });
    }

    // ---------- Helpers privados ----------
    private int ObtenerEmpresaId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    private List<string> ErroresLegibles()
    {
        var lista = new List<string>();
        foreach (var (clave, estado) in ModelState)
        {
            foreach (var error in estado.Errors)
            {
                var texto = string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Hay un dato no válido." : error.ErrorMessage;
                var m = Regex.Match(clave, @"^Lineas\[(\d+)\]");
                lista.Add(m.Success ? $"Fila {int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) + 1}: {texto}" : texto);
            }
        }
        return lista.Distinct().ToList();
    }
}