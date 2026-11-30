using System.Text.RegularExpressions;

namespace LexiFR.VisualStudio;

// Guarda lo que se encontró: texto, categoría, posición, estado y significado.
// Una clase record permite crear una copia con "with" cuando cambian datos.
public sealed record TokenLexico(
    string Lexema,
    string Tipo,
    int Posicion,
    int Longitud,
    string Estado = "Reconocido",
    string Sugerencia = "",
    string Explicacion = "",
    string Significado = ""
);

// Separa el texto en tokens utilizando expresiones regulares.
public static class AnalizadorLexico
{
    // Reconoce letras Unicode (incluye tildes francesas), números, puntuación y otros caracteres.
    // Conservar los offsets permite resaltar y corregir el token exacto en el editor.
    private static readonly Regex Patron = new(
        @"(?<CADENA>""(?:[^""\\]|\\.)*"")|(?<PALABRA>\p{L}+(?:['’]\p{L}+)*(?:-\p{L}+(?:['’]\p{L}+)*)*)|(?<NUMERO>\d+(?:[.,]\d+)?)|(?<OPERADOR>[+\-*/=])|(?<SIGNO>[.,;:!?…«»()\[\]{}""'])|(?<ESPACIO>\s+)|(?<OTRO>.)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    // Recorre las coincidencias, las clasifica y crea la lista de resultados.
    public static List<TokenLexico> Tokenizar(string texto)
    {
        var resultado = new List<TokenLexico>();
        foreach (Match match in Patron.Matches(texto))
        {
            // El primer grupo que coincide determina la categoría del token.
            string tipo = match.Groups["CADENA"].Success ? "CADENA" :
                          match.Groups["PALABRA"].Success ? "PALABRA" :
                          match.Groups["NUMERO"].Success ? "NÚMERO" :
                          match.Groups["OPERADOR"].Success ? "OPERADOR" :
                          match.Groups["SIGNO"].Success ? "SIGNO" :
                          match.Groups["ESPACIO"].Success ? "ESPACIO" : "DESCONOCIDO";

            // Los espacios sólo separan tokens: no se muestran en la tabla.
            if (tipo == "ESPACIO") continue;

            // Los símbolos fuera de los patrones se registran como error léxico.
            bool desconocido = tipo == "DESCONOCIDO";
            resultado.Add(new TokenLexico(
                match.Value, tipo, match.Index, match.Length,
                desconocido ? "Error léxico" : "Reconocido",
                "", desconocido ? "Símbolo no contemplado en los patrones del analizador." : ""));
        }
        return resultado;
    }
}
