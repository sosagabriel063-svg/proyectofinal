using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Inventario.Services;

/// <summary>
/// Respaldo local: se usa cuando no hay clave de API, no hay internet o la API no responde.
/// Para agregar palabras, añade una línea a Reglas.
/// </summary>
public static class EmojiProductos
{
    public const string Defecto = "📦";

    // (emoji, palabras clave separadas por espacio). Las palabras van en minúscula y SIN acentos.
    private static readonly (string Emoji, string Palabras)[] Reglas =
    {
        ("📱", "telefono celular movil smartphone iphone"),
        ("💻", "laptop computadora portatil notebook"),
        ("📺", "televisor tv television pantalla"),
        ("🔌", "cable cargador enchufe extension"),
        ("💡", "bombillo bombilla lampara foco"),
        ("🔋", "bateria pila"),
        ("🎧", "audifono auricular headset"),
        ("⌨️", "teclado"),
        ("🖱️", "mouse raton"),
        ("🖨️", "impresora"),
        ("📷", "camara"),
        ("⌚", "reloj"),
        ("👟", "zapato tenis zapatilla"),
        ("👕", "camisa camiseta blusa"),
        ("👖", "pantalon jeans"),
        ("👗", "vestido falda"),
        ("🧢", "gorra sombrero"),
        ("🎒", "mochila bolso maleta"),
        ("👓", "lente gafa"),
        ("🍚", "arroz"),
        ("🍞", "pan"),
        ("🥛", "leche"),
        ("🥚", "huevo"),
        ("🥩", "carne"),
        ("🍗", "pollo"),
        ("🐟", "pescado"),
        ("🧀", "queso"),
        ("☕", "cafe"),
        ("🍬", "azucar dulce caramelo"),
        ("💧", "agua"),
        ("🥤", "refresco jugo soda"),
        ("🍺", "cerveza"),
        ("🍎", "manzana"),
        ("🍌", "banana guineo platano"),
        ("🥑", "aguacate"),
        ("🍅", "tomate"),
        ("🥔", "papa"),
        ("🥕", "zanahoria"),
        ("🧂", "sal"),
        ("🧼", "jabon detergente"),
        ("🧻", "higienico servilleta"),
        ("🧹", "escoba"),
        ("💊", "medicina pastilla"),
        ("🔨", "martillo"),
        ("🔧", "llave"),
        ("🔩", "tornillo tuerca"),
        ("🎨", "pintura"),
        ("🧱", "cemento ladrillo bloque"),
        ("🚪", "puerta"),
        ("🚿", "ducha"),
        ("🌀", "ventilador abanico"),
        ("🧊", "hielo nevera congelador"),
        ("🛏️", "cama colchon"),
        ("🛋️", "sofa sillon"),
        ("🔪", "cuchillo"),
        ("🍴", "cuchara tenedor cubierto"),
        ("✂️", "tijera"),
        ("⚽", "balon pelota"),
        ("🚲", "bicicleta"),
        ("🏍️", "moto motocicleta"),
        ("🚌", "guagua autobus"),
        ("🚚", "camion"),
        ("🚗", "carro vehiculo"),
        ("📚", "libro libreta"),
        ("✏️", "lapiz lapicero"),
        ("🪑", "silla"),
    };

    private static readonly Dictionary<string, string> Mapa = ConstruirMapa();

    public static string Sugerir(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return Defecto;

        var texto = QuitarAcentos(nombre.ToLowerInvariant());
        foreach (var palabra in Regex.Split(texto, "[^a-z0-9]+"))
        {
            if (palabra.Length == 0) continue;
            foreach (var candidata in Variantes(palabra))
                if (Mapa.TryGetValue(candidata, out var emoji))
                    return emoji;
        }
        return Defecto;
    }

    /// <summary>
    /// Comprueba que el texto sea un emoji (uno solo, con sus modificadores) y nada más.
    /// Se usa para validar lo que llega del formulario y lo que responde la API.
    /// </summary>
    public static bool EsEmojiValido(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return false;
        texto = texto.Trim();
        if (texto.Length > 16) return false;

        var hayPictograma = false;
        foreach (var r in texto.EnumerateRunes())
        {
            switch (Rune.GetUnicodeCategory(r))
            {
                case UnicodeCategory.OtherSymbol:      // el dibujo en sí
                    hayPictograma = true;
                    break;
                case UnicodeCategory.ModifierSymbol:   // tonos de piel
                case UnicodeCategory.NonSpacingMark:   // selector de variación (U+FE0F)
                case UnicodeCategory.EnclosingMark:    // marco de tecla (U+20E3)
                    break;
                case UnicodeCategory.Format when r.Value == 0x200D: // unión de emojis (ZWJ)
                    break;
                default:
                    return false;                       // letras, números, espacios, etiquetas HTML...
            }
        }
        return hayPictograma;
    }

    // "celulares" -> "celulares", "celular"; "pilas" -> "pilas", "pila"
    private static IEnumerable<string> Variantes(string palabra)
    {
        yield return palabra;
        if (palabra.Length > 3 && palabra.EndsWith("es")) yield return palabra[..^2];
        if (palabra.Length > 2 && palabra.EndsWith('s')) yield return palabra[..^1];
    }

    private static string QuitarAcentos(string texto)
    {
        var sb = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString();
    }

    private static Dictionary<string, string> ConstruirMapa()
    {
        var mapa = new Dictionary<string, string>();
        foreach (var (emoji, palabras) in Reglas)
            foreach (var p in palabras.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                mapa.TryAdd(p, emoji);
        return mapa;
    }
}
