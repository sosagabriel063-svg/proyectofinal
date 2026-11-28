namespace Inventario.Models;

/// <summary>Entidad que representa una empresa y su administrador.</summary>
public class Empresa
{
    public int Id { get; set; }
    public string NombreEmpresa { get; set; } = "";

    /// <summary>Nombre del admin, normalizado (minúsculas, sin espacios). Único.</summary>
    public string NombreAdmin { get; set; } = "";

    /// <summary>El RNC del login nunca se guarda en texto plano: solo su hash (PBKDF2).</summary>
    public string RncHash { get; set; } = "";

    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public DateTime CreadoEn { get; set; } = DateTime.UtcNow;

    // ---- Perfil que se imprime en la factura (se llena en la página Vender) ----
    public string? Telefono { get; set; }
    public string? Ubicacion { get; set; }

    /// <summary>RNC que se imprime en la factura. Es opcional y distinto del RNC del login.</summary>
    public string? RncEmpresa { get; set; }

    /// <summary>Frase al pie de la factura, por ejemplo "Gracias por preferirnos".</summary>
    public string? Eslogan { get; set; }

    public string ColorPrimario { get; set; } = "#722f37"; // Vino por defecto
public string ColorFondo { get; set; } = "#2b2b2b";    // Grafito por defecto
public string? LogoRuta { get; set; }                  // Ej: "/uploads/logos/empresa_1.png"
}
