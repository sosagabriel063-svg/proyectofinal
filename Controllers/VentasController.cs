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
public class VentasController : Controller
{
    private readonly IEmpresaService _empresa;
    private readonly IVentaService _ventas;

    public VentasController(IEmpresaService empresa, IVentaService ventas)
    {
        _empresa = empresa;
        _ventas = ventas;
    }

    // ---------- Página Vender ----------
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var modelo = await ConstruirAsync();
        if (TempData["AbrirSecuencias"] is true) modelo.AbrirSecuencias = true;
        if (TempData["AbrirClientes"] is true) modelo.AbrirClientes = true;
        if (TempData["AbrirVendedores"] is true) modelo.AbrirVendedores = true;
        return View(modelo);
    }

    // ---------- Búsqueda de productos (por nombre, lote o emoji) ----------
    [HttpGet, EnableRateLimiting("buscar")]
    public async Task<IActionResult> Buscar(string? q)
    {
        var resultados = await _ventas.BuscarAsync(ObtenerEmpresaId(), q);
        return Json(resultados);
    }

    // ---------- Cobrar: lo llama el JavaScript y responde JSON ----------
    [HttpPost]
    public async Task<IActionResult> Cobrar(NuevaVentaViewModel venta)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { errores = MensajesDeError() });

        var resultado = await _ventas.CobrarAsync(ObtenerEmpresaId(), venta);
        if (!resultado.Exito)
            return BadRequest(new { errores = resultado.Errores });

        return Json(new { ok = true, ticketUrl = Url.Action(nameof(Ticket), new { id = resultado.VentaId }) });
    }

    // ---------- Ticket de 80 mm ----------
    [HttpGet]
    public async Task<IActionResult> Ticket(int id)
    {
        var venta = await _ventas.ObtenerVentaAsync(ObtenerEmpresaId(), id);
        if (venta is null) return NotFound();
        return View(venta);
    }

    // ---------- Anular una factura completa ----------
    [HttpPost]
    public async Task<IActionResult> Anular(int id, string? motivo)
    {
        motivo = motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length < 5 || motivo.Length > 200
            || !Regex.IsMatch(motivo, @"^[\p{L}\p{N} .,;:!¡?¿()/%-]+\z"))
        {
            TempData["Error"] = "Escribe el motivo de la anulación (entre 5 y 200 caracteres, sin símbolos raros).";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _ventas.AnularAsync(ObtenerEmpresaId(), id, motivo);
        if (resultado.NoEncontrada) return NotFound();

        if (resultado.Exito) TempData["Exito"] = "Factura anulada. Los productos volvieron a su lote.";
        else TempData["Error"] = resultado.Error ?? "No se pudo anular la factura.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Reembolsar o anular un solo producto de la factura ----------
    [HttpPost]
    public async Task<IActionResult> ReembolsarProducto(int ventaId, int ventaLineaId, decimal cantidad, string? motivo)
    {
        motivo = motivo?.Trim();
        if (string.IsNullOrEmpty(motivo) || motivo.Length < 5 || motivo.Length > 200
            || !Regex.IsMatch(motivo, @"^[\p{L}\p{N} .,;:!¡?¿()/%-]+\z"))
        {
            TempData["Error"] = "Escribe el motivo de la anulación del producto (entre 5 y 200 caracteres, sin símbolos raros).";
            return RedirectToAction(nameof(Index));
        }

        var resultado = await _ventas.ReembolsarLineaAsync(ObtenerEmpresaId(), ventaId, ventaLineaId, cantidad, motivo);
        if (resultado.NoEncontrada) return NotFound();

        if (resultado.Exito) TempData["Exito"] = "Producto anulado y devuelto a su lote.";
        else TempData["Error"] = resultado.Error ?? "No se pudo anular el producto.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Perfil de la empresa ----------
    [HttpPost]
    public async Task<IActionResult> GuardarPerfil(PerfilEmpresaViewModel perfil)
    {
        if (!ModelState.IsValid)
        {
            var modelo = await ConstruirAsync(perfil: perfil);
            modelo.ErroresPerfil = MensajesDeError();
            modelo.AbrirPerfil = true;
            return View("Index", modelo);
        }

        await _empresa.GuardarPerfilAsync(ObtenerEmpresaId(), perfil);
        TempData["Exito"] = "Perfil guardado.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Secuencias de NCF ----------
    [HttpPost]
    public async Task<IActionResult> CrearSecuencia(SecuenciaNcfViewModel nuevaSecuencia)
    {
        string? error = null;

        if (ModelState.IsValid)
        {
            var (exito, mensaje) = await _empresa.CrearSecuenciaAsync(ObtenerEmpresaId(), nuevaSecuencia);
            if (exito)
            {
                TempData["Exito"] = "Secuencia agregada.";
                TempData["AbrirSecuencias"] = true;
                return RedirectToAction(nameof(Index));
            }
            error = mensaje;
        }

        var modelo = await ConstruirAsync(secuencia: nuevaSecuencia);
        modelo.ErroresSecuencia = MensajesDeError();
        if (error is not null) modelo.ErroresSecuencia.Add(error);
        modelo.AbrirSecuencias = true;
        return View("Index", modelo);
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstadoSecuencia(int id, bool activa)
    {
        var existe = await _empresa.CambiarEstadoSecuenciaAsync(ObtenerEmpresaId(), id, activa);
        if (!existe) return NotFound();

        TempData["Exito"] = activa ? "Secuencia activada." : "Secuencia desactivada.";
        TempData["AbrirSecuencias"] = true;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Clientes ----------
    [HttpPost]
    public async Task<IActionResult> CrearCliente(ClienteViewModel nuevoCliente)
    {
        if (!ModelState.IsValid)
        {
            var modelo = await ConstruirAsync(cliente: nuevoCliente);
            modelo.ErroresCliente = MensajesDeError();
            modelo.AbrirClientes = true;
            return View("Index", modelo);
        }

        await _empresa.CrearClienteAsync(ObtenerEmpresaId(), nuevoCliente);
        TempData["Exito"] = "Cliente agregado.";
        TempData["AbrirClientes"] = true;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstadoCliente(int id, bool activo)
    {
        var existe = await _empresa.CambiarEstadoClienteAsync(ObtenerEmpresaId(), id, activo);
        if (!existe) return NotFound();

        TempData["Exito"] = activo ? "Cliente activado." : "Cliente desactivado.";
        TempData["AbrirClientes"] = true;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Vendedores ----------
    [HttpPost]
    public async Task<IActionResult> CrearVendedor(VendedorViewModel nuevoVendedor)
    {
        if (!ModelState.IsValid)
        {
            var modelo = await ConstruirAsync(vendedor: nuevoVendedor);
            modelo.ErroresVendedor = MensajesDeError();
            modelo.AbrirVendedores = true;
            return View("Index", modelo);
        }

        await _empresa.CrearVendedorAsync(ObtenerEmpresaId(), nuevoVendedor);
        TempData["Exito"] = "Vendedor agregado.";
        TempData["AbrirVendedores"] = true;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstadoVendedor(int id, bool activo)
    {
        var existe = await _empresa.CambiarEstadoVendedorAsync(ObtenerEmpresaId(), id, activo);
        if (!existe) return NotFound();

        TempData["Exito"] = activo ? "Vendedor activado." : "Vendedor desactivado.";
        TempData["AbrirVendedores"] = true;
        return RedirectToAction(nameof(Index));
    }

    // ---------- Helpers privados ----------
    private async Task<VentasIndexViewModel> ConstruirAsync(
        PerfilEmpresaViewModel? perfil = null, SecuenciaNcfViewModel? secuencia = null,
        ClienteViewModel? cliente = null, VendedorViewModel? vendedor = null)
    {
        var empresaId = ObtenerEmpresaId();
        var guardado = await _empresa.ObtenerPerfilAsync(empresaId) ?? new PerfilEmpresaViewModel();
        var completo = !string.IsNullOrWhiteSpace(guardado.Telefono) && !string.IsNullOrWhiteSpace(guardado.Ubicacion);

        if (perfil is not null) perfil.NombreEmpresa = guardado.NombreEmpresa;

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4));
        var secuencias = await _empresa.ListarSecuenciasAsync(empresaId);

        return new VentasIndexViewModel
        {
            Perfil = perfil ?? guardado,
            NuevaSecuencia = secuencia ?? new SecuenciaNcfViewModel(),
            NuevoCliente = cliente ?? new ClienteViewModel(),
            NuevoVendedor = vendedor ?? new VendedorViewModel(),
            Secuencias = secuencias,
            SecuenciasVigentes = secuencias.Where(s => s.Estado(hoy) == "Vigente").ToList(),
            Clientes = await _empresa.ListarClientesAsync(empresaId),
            Vendedores = await _empresa.ListarVendedoresAsync(empresaId),
            Ventas = await _ventas.ListarVentasAsync(empresaId),
            PerfilCompleto = completo,
            AbrirPerfil = !completo
        };
    }

    private int ObtenerEmpresaId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!, CultureInfo.InvariantCulture);

    private List<string> MensajesDeError() =>
        ModelState.Values
            .SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Hay un dato no válido." : e.ErrorMessage)
            .Distinct()
            .ToList();
}