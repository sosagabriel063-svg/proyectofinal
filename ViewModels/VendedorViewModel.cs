using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

public class VendedorViewModel
{
    [Required(ErrorMessage = "El nombre del vendedor es obligatorio.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 80 caracteres.")]
    [RegularExpression(@"^[\p{L} .'-]+\z", ErrorMessage = "El nombre del vendedor solo admite letras, espacios, punto, apóstrofe y guion.")]
    public string Nombre { get; set; } = "";
}
