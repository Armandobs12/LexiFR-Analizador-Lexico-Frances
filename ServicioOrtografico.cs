using System.Net.Http;
using WeCantSpell.Hunspell;

namespace LexiFR.VisualStudio;

// Consulta Hunspell para revisar si una palabra está bien escrita en francés.
public sealed class ServicioOrtografico
{
    // Dirección pública desde donde se descargan las reglas francesas.
    private const string BaseUrl = "https://raw.githubusercontent.com/wooorm/dictionaries/main/dictionaries/fr/";
    private static readonly HttpClient Cliente = new() { Timeout = TimeSpan.FromSeconds(45) };
    // Prefijos comunes en francés: j'aime, l'école, d'accord, etc.
    private static readonly HashSet<string> Prefijos = new(StringComparer.OrdinalIgnoreCase)
    {
        "j", "l", "d", "c", "n", "m", "t", "s", "qu", "jusqu", "lorsqu", "puisqu"
    };
    // Objeto del diccionario una vez que se ha cargado.
    private WordList? diccionario;
    public bool Disponible => diccionario != null;
    public string Carpeta => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LexiFR", "Diccionarios");

    // Carga el diccionario del disco o lo descarga si es la primera ejecución.
    public async Task InicializarAsync()
    {
        Directory.CreateDirectory(Carpeta);
        string rutaDic = Path.Combine(Carpeta, "fr.dic");
        string rutaAff = Path.Combine(Carpeta, "fr.aff");
        if (!File.Exists(rutaDic) || !File.Exists(rutaAff))
        {
            // Descarga solamente los archivos públicos del diccionario, no el texto del usuario.
            // Descarga a ficheros temporales para evitar diccionarios incompletos.
            string tmpAff = rutaAff + ".tmp";
            string tmpDic = rutaDic + ".tmp";
            try
            {
                byte[] aff = await Cliente.GetByteArrayAsync(BaseUrl + "index.aff");
                byte[] dic = await Cliente.GetByteArrayAsync(BaseUrl + "index.dic");
                await File.WriteAllBytesAsync(tmpAff, aff);
                await File.WriteAllBytesAsync(tmpDic, dic);
                File.Move(tmpAff, rutaAff, true);
                File.Move(tmpDic, rutaDic, true);
            }
            finally
            {
                if (File.Exists(tmpAff)) File.Delete(tmpAff);
                if (File.Exists(tmpDic)) File.Delete(tmpDic);
            }
        }
        // CreateFromFiles usa la ruta .dic y su archivo .aff correspondiente.
        diccionario = WordList.CreateFromFiles(rutaDic);
    }

    // Devuelve si la palabra es correcta, una sugerencia y la explicación.
    public (bool Correcta, string Sugerencia, string Detalle) Revisar(string palabra)
    {
        // Si no hay diccionario, no marca las palabras como errores inventados.
        if (diccionario == null)
            return (true, "", "Ortografía sin verificar: el diccionario no está disponible.");

        if (diccionario.Check(palabra)) return (true, "", "Palabra encontrada en el diccionario francés.");

        // Las contracciones francesas (j'aime, l'école) tienen prefijos con apóstrofo.
        // También se contemplan compuestos con guion.
        var partes = System.Text.RegularExpressions.Regex.Split(palabra, "(['’-])");
        // Guarda las partes no reconocidas y su primera sugerencia.
        var errores = new List<(string Palabra, string Reemplazo)>();
        for (int i = 0; i < partes.Length; i++)
        {
            string parte = partes[i];
            if (parte is "'" or "’" or "-" || string.IsNullOrWhiteSpace(parte)) continue;
            bool esPrefijo = i + 1 < partes.Length &&
                            (partes[i + 1] is "'" or "’") && Prefijos.Contains(parte);
            if (esPrefijo || diccionario.Check(parte)) continue;
            string sugerida = diccionario.Suggest(parte).FirstOrDefault() ?? "";
            errores.Add((parte, sugerida));
        }
        if (errores.Count == 0) return (true, "", "Contracción o composición reconocida.");

        // Reemplazar sólo la porción equivocada para preservar la contracción completa.
        string corregida = palabra;
        foreach (var e in errores)
        {
            if (!string.IsNullOrEmpty(e.Reemplazo))
            {
                int pos = corregida.IndexOf(e.Palabra, StringComparison.OrdinalIgnoreCase);
                if (pos >= 0) corregida = corregida.Remove(pos, e.Palabra.Length).Insert(pos, e.Reemplazo);
            }
        }
        string sugerencia = corregida == palabra ? "" : corregida;
        return (false, sugerencia,
            "Posible error ortográfico en: " + string.Join(", ", errores.Select(x => x.Palabra)) +
            (sugerencia.Length > 0 ? ". Sugerencia: " + sugerencia : ". No se encontró sugerencia."));
    }
}
