using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

/// <summary>Hereda Admin y Rnc del login, así las reglas de validación viven en un solo lugar.</summary>
public class RegistroViewModel : LoginViewModel
{
    [Required(ErrorMessage = "El nombre de la empresa es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El nombre de la empresa debe tener entre 2 y 100 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,&'-]+\z", ErrorMessage = "El nombre de la empresa contiene caracteres no permitidos.")]
    public string NombreEmpresa { get; set; } = "";
}
