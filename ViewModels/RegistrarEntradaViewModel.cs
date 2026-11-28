using System.ComponentModel.DataAnnotations;
using Inventario.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Inventario.ViewModels;

public class LineaEntradaViewModel
{
    /// <summary>Id de la línea al editar una entrada (vacío en las líneas nuevas). El servidor comprueba que sea de esa entrada.</summary>
    public int? Id { get; set; }

    [Required(ErrorMessage = "El artículo es obligatorio.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "El artículo debe tener entre 2 y 100 caracteres.")]
    [RegularExpression(@"^[\p{L}\p{N} .,&'/%()+-]+\z", ErrorMessage = "El artículo contiene caracteres no permitidos.")]
    public string Articulo { get; set; } = "";

    [Required(ErrorMessage = "El número de lote es obligatorio.")]
    [StringLength(30, ErrorMessage = "El lote admite hasta 30 caracteres.")]
    [RegularExpression(@"^[A-Za-z0-9._/-]+\z", ErrorMessage = "El lote solo admite letras, números, punto, guion, barra y guion bajo.")]
    public string Lote { get; set; } = "";

    [Range(typeof(decimal), "0.001", "1000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "La cantidad debe ser mayor que cero.")]
    public decimal Cantidad { get; set; }

    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio unitario debe ser mayor que cero.")]
    public decimal PrecioUnitario { get; set; }

    [Range(typeof(decimal), "0.01", "1000000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "El precio de venta debe ser mayor que cero.")]
    public decimal PrecioVenta { get; set; }

    public int ImpuestoId { get; set; }

    /// <summary>Emoji del producto. Si llega vacío o inválido, el servidor lo reemplaza.</summary>
    public string Emoji { get; set; } = "";
}

public class RegistrarEntradaViewModel : IValidatableObject
{
    [Required(ErrorMessage = "La fecha es obligatoria.")]
    public DateOnly? Fecha { get; set; }

    /// <summary>true = los precios que se escriben ya incluyen el ITBIS.</summary>
    public bool PreciosIncluyenItbis { get; set; }

    [MinLength(1, ErrorMessage = "Agrega al menos un artículo.")]
    [MaxLength(100, ErrorMessage = "Máximo 100 artículos por entrada.")]
    public List<LineaEntradaViewModel> Lineas { get; set; } = new();

    // Solo sirven para dibujar la pantalla: nunca se aceptan desde el formulario.
    [BindNever, ValidateNever]
    public int? EntradaId { get; set; }   // null = registrando; con valor = editando esa entrada

    [BindNever, ValidateNever]
    public List<Impuesto> ImpuestosDisponibles { get; set; } = new();

    [BindNever, ValidateNever]
    public List<EntradaInventario> Historial { get; set; } = new();

    [BindNever, ValidateNever]
    public List<string> Errores { get; set; } = new();

    public static DateOnly Hoy() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4)); // hora de República Dominicana

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Fecha is { } f && f > Hoy())
            yield return new ValidationResult("La fecha no puede ser futura.", new[] { nameof(Fecha) });
    }
}

/// <summary>Datos que recibe la vista parcial de cada fila de la tabla.</summary>
public record FilaEntrada(string Indice, LineaEntradaViewModel Linea, IReadOnlyList<Impuesto> Impuestos);
