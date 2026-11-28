using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

public class LoginViewModel
{
    [Required(ErrorMessage = "El nombre de admin es obligatorio.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El admin debe tener entre 2 y 50 caracteres.")]
    [RegularExpression(@"^[A-Za-z0-9._-]+\z", ErrorMessage = "El admin solo admite letras, números, punto, guion y guion bajo.")]
    public string Admin { get; set; } = "";

    [Required(ErrorMessage = "El RNC es obligatorio.")]
    [StringLength(11, MinimumLength = 2, ErrorMessage = "El RNC debe tener entre 2 y 11 dígitos.")]
    [RegularExpression(@"^[0-9]+\z", ErrorMessage = "El RNC solo admite números.")]
    public string Rnc { get; set; } = "";
}
