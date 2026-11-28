using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Inventario.ViewModels;

public class PerfilEmpresaViewModel
{
    /// <summary>Solo se muestra: es el nombre con el que se registró la empresa.</summary>
    [BindNever, ValidateNever]
    public string NombreEmpresa { get; set; } = "";

    [Required(ErrorMessage = "El teléfono es obligatorio.")]
    [RegularExpression(@"^[0-9 +()-]{7,20}\z", ErrorMessage = "El teléfono solo admite números, espacios, +, - y paréntesis (7 a 20 caracteres).")]
    public string Telefono { get; set; } = "";

    [Required(ErrorMessage = "La ubicación es obligatoria.")]
    [StringLength(150, MinimumLength = 5, ErrorMessage = "La ubicación debe tener entre 5 y 150 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,#/°-]+\z", ErrorMessage = "La ubicación contiene caracteres no permitidos.")]
    public string Ubicacion { get; set; } = "";

    /// <summary>Opcional: hay empresas que no tienen RNC.</summary>
    [RegularExpression(@"^([0-9]{9}|[0-9]{11})?\z", ErrorMessage = "El RNC debe tener 9 dígitos (o 11 si es una cédula), solo números.")]
    public string? Rnc { get; set; }

    [StringLength(120, ErrorMessage = "El eslogan admite hasta 120 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,;:!¡?¿'""()&%/+-]*\z", ErrorMessage = "El eslogan contiene caracteres no permitidos.")]
    public string? Eslogan { get; set; }

    // ---- Personalización visual ----
    public string ColorPrimario { get; set; } = "#722f37";
    public string ColorFondo { get; set; } = "#2b2b2b";

    [BindNever, ValidateNever]
    public string? LogoRuta { get; set; }

    public IFormFile? Logo { get; set; }
}