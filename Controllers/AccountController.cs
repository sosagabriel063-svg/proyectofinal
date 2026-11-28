using System.Security.Claims;
using Inventario.Models;
using Inventario.Services;
using Inventario.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Inventario.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly IAuthService _auth;

    public AccountController(IAuthService auth) => _auth = auth;

    // ---------- LOGIN ----------
    [HttpGet]
    public IActionResult Login() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new LoginViewModel());

    [HttpPost, EnableRateLimiting("login")]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return MostrarLogin(model);

        var resultado = await _auth.LoginAsync(model.Admin, model.Rnc);

        switch (resultado.Estado)
        {
            case EstadoLogin.Exitoso:
                await IniciarSesionAsync(resultado.Empresa!);
                return RedirectToAction("Index", "Home");

            case EstadoLogin.NoRegistrado:
                TempData["Aviso"] = "Ese acceso no existe todavía. Regístrate para continuar.";
                return RedirectToAction(nameof(Registro));

            case EstadoLogin.Bloqueado:
                ModelState.AddModelError("", "Demasiados intentos fallidos. Intenta de nuevo más tarde.");
                break;

            default:
                ModelState.AddModelError("", "Credenciales inválidas.");
                break;
        }
        return MostrarLogin(model);
    }

    // ---------- REGISTRO ----------
    [HttpGet]
    public IActionResult Registro() =>
        User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new RegistroViewModel());

    [HttpPost, EnableRateLimiting("registro")]
    public async Task<IActionResult> Registro(RegistroViewModel model)
    {
        if (!ModelState.IsValid)
            return MostrarRegistro(model);

        var empresa = await _auth.RegistrarAsync(model.NombreEmpresa, model.Admin, model.Rnc);
        if (empresa is null)
        {
            ModelState.AddModelError(nameof(model.Admin), "No se pudo completar el registro con esos datos.");
            return MostrarRegistro(model);
        }

        await IniciarSesionAsync(empresa);
        return RedirectToAction("Index", "Home");
    }

    // ---------- LOGOUT ----------
    [HttpPost, Authorize]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    // ---------- Helpers privados ----------
    private async Task IniciarSesionAsync(Empresa empresa)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, empresa.Id.ToString()),
            new(ClaimTypes.Name, empresa.NombreAdmin),
            new("empresa", empresa.NombreEmpresa)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity));
    }

    // Nunca devolvemos el RNC al HTML.
    private IActionResult MostrarLogin(LoginViewModel model)
    {
        ModelState.Remove(nameof(model.Rnc));
        model.Rnc = "";
        return View(model);
    }

    private IActionResult MostrarRegistro(RegistroViewModel model)
    {
        ModelState.Remove(nameof(model.Rnc));
        model.Rnc = "";
        return View(model);
    }
}
