using System.Net.Http;
using System.Text.Json;

namespace LexiFR.VisualStudio;

// Indica dónde ocurre un posible error y cómo corregirlo.
public sealed record AlertaGramatical(int Posicion, int Longitud, string Mensaje, string Sugerencia);

// Revisión gramatical opcional mediante LanguageTool (requiere internet).
public static class ServicioGramatical
{
    private static readonly HttpClient Cliente = new() { Timeout = TimeSpan.FromSeconds(35) };

    // Envía el texto después de pedir permiso y convierte la respuesta en alertas.
    public static async Task<List<AlertaGramatical>> RevisarAsync(string texto)
    {
        // Esta solicitud envía el texto a un servicio externo. La interfaz pide permiso primero.
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["language"] = "fr",
            ["text"] = texto
        });
        // Espera la respuesta del servicio y comprueba si fue correcta.
        using var respuesta = await Cliente.PostAsync("https://api.languagetool.org/v2/check", form);
        respuesta.EnsureSuccessStatusCode();
        string json = await respuesta.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var alertas = new List<AlertaGramatical>();
        // Cada elemento de "matches" representa una observación gramatical.
        foreach (var elemento in doc.RootElement.GetProperty("matches").EnumerateArray())
        {
            int pos = elemento.GetProperty("offset").GetInt32();
            int largo = elemento.GetProperty("length").GetInt32();
            string mensaje = elemento.GetProperty("message").GetString() ?? "Posible error gramatical.";
            string sugerencia = "";
            if (elemento.TryGetProperty("replacements", out var reemplazos) && reemplazos.GetArrayLength() > 0)
                sugerencia = reemplazos[0].GetProperty("value").GetString() ?? "";
            alertas.Add(new AlertaGramatical(pos, largo, mensaje, sugerencia));
        }
        return alertas;
    }
}
