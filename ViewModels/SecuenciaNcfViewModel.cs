using System.ComponentModel.DataAnnotations;

namespace Inventario.ViewModels;

public class SecuenciaNcfViewModel : IValidatableObject
{
    [Required(ErrorMessage = "El tipo de comprobante es obligatorio.")]
    [RegularExpression(@"^[Bb][0-9]{2}\z", ErrorMessage = "El tipo debe ser una B y dos números, por ejemplo B02.")]
    public string Tipo { get; set; } = "";

    [Required(ErrorMessage = "La descripción es obligatoria.")]
    [StringLength(60, MinimumLength = 3, ErrorMessage = "La descripción debe tener entre 3 y 60 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,()/-]+\z", ErrorMessage = "La descripción contiene caracteres no permitidos.")]
    public string Descripcion { get; set; } = "";

    [Required(ErrorMessage = "Escribe desde qué número empieza el rango.")]
    [Range(1, 99999999, ErrorMessage = "El número inicial debe estar entre 1 y 99,999,999.")]
    public long? Desde { get; set; }

    [Required(ErrorMessage = "Escribe hasta qué número llega el rango.")]
    [Range(1, 99999999, ErrorMessage = "El número final debe estar entre 1 y 99,999,999.")]
    public long? Hasta { get; set; }

    public DateOnly? FechaVencimiento { get; set; }

    public bool ExigeRncCliente { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Desde is { } d && Hasta is { } h && h < d)
            yield return new ValidationResult("El número final no puede ser menor que el inicial.", new[] { nameof(Hasta) });

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4)); // hora de República Dominicana
        if (FechaVencimiento is { } v && v < hoy)
            yield return new ValidationResult("La fecha de vencimiento ya pasó.", new[] { nameof(FechaVencimiento) });
    }
}
