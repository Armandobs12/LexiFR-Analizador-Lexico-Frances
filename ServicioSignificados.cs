using System.Collections.Concurrent;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace LexiFR.VisualStudio;

/// <summary>
/// Vocabulario bilingüe de apoyo. Hunspell valida ortografía, pero NO traduce:
/// los significados se obtienen del archivo de vocabulario o, con permiso, de MyMemory.
/// </summary>
public static class ServicioSignificados
{
    private static readonly HttpClient Cliente = new() { Timeout = TimeSpan.FromSeconds(15) };
    // Guarda las traducciones en línea ya consultadas y evita repetir solicitudes.
    private static readonly ConcurrentDictionary<string, string> TraduccionesConsultadas =
        new(StringComparer.OrdinalIgnoreCase);

    // Las traducciones están en un archivo de texto para no llenar el código
    // con cientos de líneas. El proyecto copia ese archivo junto al programa.
    private static readonly Dictionary<string, string> Vocabulario = CargarVocabulario();

    // Lee el archivo: a la izquierda está la palabra y a la derecha su significado.
    private static Dictionary<string, string> CargarVocabulario()
    {
        var palabras = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string ruta = Path.Combine(AppContext.BaseDirectory, "vocabulario_fr_es.txt");

        // Si falta el archivo, aún funcionan el análisis y la ortografía.
        if (!File.Exists(ruta)) return palabras;

        foreach (string linea in File.ReadLines(ruta))
        {
            // Ignora comentarios, líneas vacías o incompletas.
            if (string.IsNullOrWhiteSpace(linea) || linea.StartsWith('#')) continue;
            int separador = linea.IndexOf('\t');
            if (separador < 1) continue;

            string frances = linea[..separador].Trim();
            string espanol = linea[(separador + 1)..].Trim();
            if (frances.Length > 0 && espanol.Length > 0)
                palabras[frances] = espanol;
        }
        return palabras;
    }

    // Busca un significado local según el tipo de token.
    // Los símbolos se describen directamente y las palabras usan el vocabulario.
    public static string ObtenerLocal(string lexema, string tipo)
    {
        if (tipo == "NÚMERO") return "Valor numérico";
        if (tipo == "CADENA") return "Cadena de caracteres (texto entre comillas)";
        if (tipo == "OPERADOR") return lexema switch
        {
            "+" => "Suma", "-" => "Resta", "*" => "Multiplicación",
            "/" => "División", "=" => "Asignación o igualdad", _ => "Operador"
        };
        if (tipo == "SIGNO") return lexema switch
        {
            "." => "Punto", "," => "Coma", ";" => "Punto y coma",
            ":" => "Dos puntos", "!" => "Exclamación", "?" => "Interrogación",
            "(" => "Paréntesis de apertura", ")" => "Paréntesis de cierre",
            "[" => "Corchete de apertura", "]" => "Corchete de cierre",
            "{" => "Llave de apertura", "}" => "Llave de cierre",
            "\"" => "Comillas dobles", "'" => "Apóstrofo / comilla simple",
            "«" => "Comilla francesa de apertura", "»" => "Comilla francesa de cierre",
            "…" => "Puntos suspensivos", _ => "Signo de puntuación"
        };
        if (tipo != "PALABRA") return "";

        string clave = lexema.Trim().Replace('’', '\'').ToLowerInvariant();
        if (TraduccionesConsultadas.TryGetValue(clave, out string? online)) return online;
        if (Vocabulario.TryGetValue(clave, out string? traduccion)) return traduccion;
        return ""; // Nunca inventar un significado si no está registrado.
    }

    // Si una palabra no está en nuestro archivo, consulta un traductor externo.
    // Esta función sólo se ejecuta después de que el usuario dé permiso.
    public static async Task<string> ConsultarEnLineaAsync(string palabra)
    {
        if (string.IsNullOrWhiteSpace(palabra) || palabra.Length > 120)
            throw new ArgumentException("Selecciona una palabra francesa de hasta 120 caracteres.");

        string clave = palabra.Trim().Replace('’', '\'').ToLowerInvariant();
        if (TraduccionesConsultadas.TryGetValue(clave, out string? guardada)) return guardada;
        if (Vocabulario.TryGetValue(clave, out string? local)) return local;

        // Sólo la palabra seleccionada se envía a MyMemory después de autorizarlo.
        string url = "https://api.mymemory.translated.net/get?q=" +
                     Uri.EscapeDataString(palabra) + "&langpair=fr%7Ces";
        using HttpResponseMessage respuesta = await Cliente.GetAsync(url);
        respuesta.EnsureSuccessStatusCode();
        using JsonDocument documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        JsonElement raiz = documento.RootElement;
        if (!raiz.TryGetProperty("responseStatus", out JsonElement codigo) || codigo.GetInt32() != 200)
            throw new InvalidOperationException("El servicio de traducción no pudo responder.");
        if (!raiz.TryGetProperty("responseData", out JsonElement datos) ||
            !datos.TryGetProperty("translatedText", out JsonElement texto))
            throw new InvalidOperationException("El servicio no devolvió una traducción.");
        string traducido = WebUtility.HtmlDecode(texto.GetString() ?? "").Trim();
        if (string.IsNullOrWhiteSpace(traducido) ||
            string.Equals(traducido, palabra, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("No se encontró una traducción distinta de la palabra original.");
        TraduccionesConsultadas[clave] = traducido;
        return traducido;
    }
}
