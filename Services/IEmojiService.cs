namespace Inventario.Services;

public interface IEmojiService
{
    /// <summary>Devuelve un emoji que represente el producto. Nunca falla: si algo sale mal, usa la lista local o 📦.</summary>
    Task<string> SugerirAsync(string? nombre, CancellationToken ct = default);
}
