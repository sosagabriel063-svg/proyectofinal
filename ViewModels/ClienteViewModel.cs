using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

public class ClienteViewModel
{
    [Required(ErrorMessage = "El nombre del cliente es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 100 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,&'-]+\z", ErrorMessage = "El nombre del cliente contiene caracteres no permitidos.")]
    public string Nombre { get; set; } = "";

    [RegularExpression(@"^([0-9 +()-]{7,20})?\z", ErrorMessage = "El teléfono solo admite números, espacios, +, - y paréntesis (7 a 20 caracteres).")]
    public string? Telefono { get; set; }

    [RegularExpression(@"^([0-9]{9}|[0-9]{11})?\z", ErrorMessage = "El RNC o cédula debe tener 9 u 11 dígitos, solo números.")]
    public string? Documento { get; set; }
}
