using System.Globalization;
using System.Security.Claims;
using Inventario.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Inventario.Controllers;

[Authorize]
public class EstadisticasController : Controller
{
    private readonly IEstadisticasService _estadisticas;

    public EstadisticasController(IEstadisticasService estadisticas) => _estadisticas = estadisticas;

    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? desde, DateOnly? hasta)
    {
        var modelo = await _estadisticas.ObtenerEstadisticasAsync(ObtenerEmpresaId(), desde, hasta);
        return View(modelo);
    }

    [HttpGet]
    public async Task<IActionResult> PdfSemanal(DateOnly inicio, DateOnly fin)
    {
        var (bytes, nombreArchivo) = await _estadisticas.GenerarPdfSemanalAsync(ObtenerEmpresaId(), inicio, fin);
        return File(bytes, "application/pdf", nombreArchivo);
    }

    private int ObtenerEmpresaId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);
}