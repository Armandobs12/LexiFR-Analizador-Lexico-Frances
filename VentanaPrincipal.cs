using System.Drawing;
using System.Text;

namespace LexiFR.VisualStudio;

// Ventana principal: editor, botones, tabla de tokens y panel de detalles.
public sealed class VentanaPrincipal : Form
{
    // Colores del diseño oscuro que ya tenía LexiFR.
    private static readonly Color Fondo = Color.FromArgb(13, 18, 30);
    private static readonly Color PanelFondo = Color.FromArgb(23, 30, 45);
    private static readonly Color EditorFondo = Color.FromArgb(16, 22, 35);
    private static readonly Color Letras = Color.FromArgb(235, 241, 249);
    private static readonly Color Apagado = Color.FromArgb(151, 165, 185);
    private static readonly Color Azul = Color.FromArgb(56, 151, 234);
    private static readonly Color Verde = Color.FromArgb(102, 217, 156);
    private static readonly Color Rojo = Color.FromArgb(255, 119, 130);
    private static readonly Color Violeta = Color.FromArgb(190, 154, 254);

    // Controles de la pantalla y servicios para analizar el texto.
    private readonly ServicioOrtografico ortografia = new();
    private readonly RichTextBox editor = new();
    private readonly RichTextBox detalle = new();
    private readonly DataGridView tabla = new();
    private readonly Label estado = new();
    private readonly Label resumen = new();
    private readonly Button botonAnalizar = new();
    private readonly Button botonGramatica = new();
    private readonly Button botonDiccionario = new();
    private readonly Button botonAplicar = new();
    private readonly Button botonTraducir = new();
    // Recuerda si el usuario aceptó consultar palabras en internet.
    private bool autorizaTraduccionEnLinea;
    private List<TokenLexico> tokens = new();
    private List<AlertaGramatical> alertasGramaticales = new();

    // Configura la ventana y asocia los eventos de teclado e inicio.
    public VentanaPrincipal()
    {
        Text = "LexiFR — Analizador léxico de francés | Visual Studio";
        Width = 1420;
        Height = 850;
        MinimumSize = new Size(1160, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Fondo;
        ForeColor = Letras;
        Font = new Font("Segoe UI", 10f);
        AutoScaleMode = AutoScaleMode.Dpi;
        KeyPreview = true;

        CrearInterfaz();
        KeyDown += AtajosTeclado;
        Shown += async (_, _) => await PrepararDiccionarioAsync();
    }

    // Construye la interfaz sin archivos Designer: organiza las secciones.
    private void CrearInterfaz()
    {
        // Las filas de encabezados y botones se ajustan al contenido. Esto evita
        // cortar textos cuando Windows usa una escala de pantalla de 125% o 150%.
        var raiz = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            BackColor = Fondo,
            Padding = new Padding(16, 0, 16, 8),
            Margin = Padding.Empty
        };
        raiz.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(raiz);

        var cabecera = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty,
            Padding = new Padding(3, 14, 3, 14),
            BackColor = Fondo
        };
        cabecera.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54));
        cabecera.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46));
        cabecera.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        raiz.Controls.Add(cabecera, 0, 0);

        var marca = new Label
        {
            Text = "LexiFR   FR",
            AutoSize = true,
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 23f, FontStyle.Bold),
            ForeColor = Letras
        };
        cabecera.Controls.Add(marca, 0, 0);

        resumen.Text = "Editor francés  •  tokens  •  ortografía";
        resumen.Dock = DockStyle.Fill;
        resumen.AutoSize = true;
        resumen.Margin = Padding.Empty;
        resumen.ForeColor = Apagado;
        resumen.TextAlign = ContentAlignment.MiddleRight;
        resumen.Font = new Font("Segoe UI", 9f);
        cabecera.Controls.Add(resumen, 1, 0);

        var cuerpo = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            BackColor = Fondo
        };
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53));
        cuerpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47));
        cuerpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        raiz.Controls.Add(cuerpo, 0, 1);

        // EDITOR: encabezado adaptable, barra de botones adaptable y editor expandible.
        var izquierda = CrearTarjeta(3);
        izquierda.Margin = new Padding(0, 0, 8, 0);
        izquierda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        izquierda.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        izquierda.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cuerpo.Controls.Add(izquierda, 0, 0);
        izquierda.Controls.Add(CrearTitulo("EDITOR DE FRANCÉS", "Escribe, pega y analiza tus oraciones"), 0, 0);

        // TableLayoutPanel impide que los tres botones se monten o desaparezcan.
        var botones = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            BackColor = PanelFondo,
            Margin = Padding.Empty,
            Padding = new Padding(11, 3, 11, 13)
        };
        botones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        botones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        botones.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
        botones.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        izquierda.Controls.Add(botones, 0, 1);

        ConfigurarBoton(botonAnalizar, "▶  Analizar (F5)", Azul);
        ConfigurarBoton(botonGramatica, "✓  Gramática", Color.FromArgb(94, 74, 178));
        ConfigurarBoton(botonDiccionario, "↓  Diccionario", Color.FromArgb(51, 65, 88));
        botones.Controls.Add(botonAnalizar, 0, 0);
        botones.Controls.Add(botonGramatica, 1, 0);
        botones.Controls.Add(botonDiccionario, 2, 0);
        botonAnalizar.Click += async (_, _) => await AnalizarAsync();
        botonGramatica.Click += async (_, _) => await RevisarGramaticaAsync();
        botonDiccionario.Click += async (_, _) => await PrepararDiccionarioAsync();

        editor.Dock = DockStyle.Fill;
        editor.Margin = new Padding(12, 0, 12, 12);
        editor.BorderStyle = BorderStyle.None;
        editor.BackColor = EditorFondo;
        editor.ForeColor = Letras;
        editor.Font = new Font("Consolas", 13f);
        editor.AcceptsTab = true;
        editor.WordWrap = true;
        editor.ScrollBars = RichTextBoxScrollBars.Vertical;
        editor.Text = "Bonjour, je suis étudiant.\nJ'aime apprendre le français.\nMercí beaucoup, bonjor !";
        editor.TextChanged += (_, _) =>
        {
            estado.Text = "Texto modificado. Presiona F5 para analizar.";
        };
        izquierda.Controls.Add(editor, 0, 2);

        // RESULTADOS: encabezados y botones con altura automática. Sólo los paneles
        // de tabla y detalle reparten el espacio restante de forma proporcional.
        var derecha = CrearTarjeta(5);
        derecha.Margin = new Padding(8, 0, 0, 0);
        derecha.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        derecha.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        derecha.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        derecha.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        derecha.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cuerpo.Controls.Add(derecha, 1, 0);

        derecha.Controls.Add(CrearTitulo("TABLA DE TOKENS", "Clasificación, significado y posibles errores"), 0, 0);
        ConfigurarTabla();
        derecha.Controls.Add(tabla, 0, 1);
        derecha.Controls.Add(CrearTitulo("DETALLE DEL ELEMENTO", "Selecciona un token para ver su significado"), 0, 2);

        detalle.ReadOnly = true;
        detalle.BorderStyle = BorderStyle.None;
        detalle.BackColor = EditorFondo;
        detalle.ForeColor = Letras;
        detalle.Font = new Font("Segoe UI", 10f);
        detalle.Dock = DockStyle.Fill;
        detalle.WordWrap = true;
        detalle.ScrollBars = RichTextBoxScrollBars.Vertical;
        detalle.Margin = new Padding(12, 0, 12, 0);
        detalle.Text = "Selecciona un token para consultar su significado en español y su análisis.";
        derecha.Controls.Add(detalle, 0, 3);

        var filaResultados = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Padding = new Padding(9, 12, 9, 13),
            Margin = Padding.Empty,
            BackColor = PanelFondo
        };
        filaResultados.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 39));
        filaResultados.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        filaResultados.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 31));
        filaResultados.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        ConfigurarBoton(botonAplicar, "Aplicar sugerencia", Color.FromArgb(49, 124, 95));
        botonAplicar.Click += (_, _) => AplicarSugerencia();
        filaResultados.Controls.Add(botonAplicar, 0, 0);
        ConfigurarBoton(botonTraducir, "Traducir palabra", Color.FromArgb(27, 119, 140));
        botonTraducir.Click += async (_, _) => await TraducirSeleccionAsync();
        filaResultados.Controls.Add(botonTraducir, 1, 0);
        var exportar = new Button();
        ConfigurarBoton(exportar, "Exportar .txt", Color.FromArgb(51, 65, 88));
        exportar.Click += (_, _) => Exportar();
        filaResultados.Controls.Add(exportar, 2, 0);
        derecha.Controls.Add(filaResultados, 0, 4);

        estado.Dock = DockStyle.Fill;
        estado.AutoSize = true;
        estado.Margin = Padding.Empty;
        estado.Padding = new Padding(0, 10, 0, 7);
        estado.TextAlign = ContentAlignment.MiddleLeft;
        estado.ForeColor = Apagado;
        estado.Font = new Font("Segoe UI", 9f);
        estado.Text = "Preparando el analizador...";
        raiz.Controls.Add(estado, 0, 2);
    }

    // Crea un contenedor reutilizable para una sección del programa.
    private static TableLayoutPanel CrearTarjeta(int filas)
    {
        var tarjeta = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = filas,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            BackColor = PanelFondo,
            Padding = Padding.Empty,
            Margin = Padding.Empty
        };
        tarjeta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return tarjeta;
    }

    // Crea el título y subtítulo de cada sección con tamaño adaptable.
    private static Control CrearTitulo(string titulo, string subtitulo)
    {
        // AutoSize en ambas filas es crucial: no colocar el texto al fondo de
        // una fila de altura fija, porque Windows recorta las letras con DPI alto.
        var contenedor = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            Padding = new Padding(14, 12, 12, 9),
            Margin = Padding.Empty,
            BackColor = PanelFondo
        };
        contenedor.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        contenedor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contenedor.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        contenedor.Controls.Add(new Label
        {
            Text = titulo,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = Letras,
            Margin = new Padding(0, 0, 0, 4),
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0);
        contenedor.Controls.Add(new Label
        {
            Text = subtitulo,
            AutoSize = true,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Apagado,
            Margin = Padding.Empty,
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 1);
        return contenedor;
    }

    // Aplica un mismo estilo visual a todos los botones.
    private static void ConfigurarBoton(Button boton, string texto, Color fondo)
    {
        boton.Text = texto;
        boton.FlatStyle = FlatStyle.Flat;
        boton.FlatAppearance.BorderSize = 0;
        boton.BackColor = fondo;
        boton.ForeColor = Color.White;
        boton.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        boton.AutoSize = true;
        boton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        boton.MinimumSize = new Size(0, 46);
        boton.Dock = DockStyle.Fill;
        boton.TextAlign = ContentAlignment.MiddleCenter;
        boton.Padding = new Padding(8, 8, 8, 8);
        boton.Margin = new Padding(3, 2, 3, 2);
        boton.Cursor = Cursors.Hand;
        boton.UseVisualStyleBackColor = false;
    }

    // Prepara la tabla y sus columnas: número, token, tipo, significado y estado.
    private void ConfigurarTabla()
    {
        tabla.Dock = DockStyle.Fill;
        tabla.Margin = new Padding(12, 0, 12, 8);
        tabla.BorderStyle = BorderStyle.None;
        tabla.BackgroundColor = EditorFondo;
        tabla.GridColor = Color.FromArgb(38, 49, 68);
        tabla.AutoGenerateColumns = false;
        tabla.AllowUserToAddRows = false;
        tabla.AllowUserToDeleteRows = false;
        tabla.AllowUserToResizeRows = false;
        tabla.ReadOnly = true;
        tabla.RowHeadersVisible = false;
        tabla.MultiSelect = false;
        tabla.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        tabla.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        tabla.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        tabla.RowTemplate.Height = 38;
        tabla.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.DisplayedCells;
        tabla.EnableHeadersVisualStyles = false;
        tabla.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(36, 46, 65);
        tabla.ColumnHeadersDefaultCellStyle.ForeColor = Letras;
        tabla.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(36, 46, 65);
        tabla.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        tabla.ColumnHeadersDefaultCellStyle.Padding = new Padding(4, 8, 4, 8);
        tabla.DefaultCellStyle.BackColor = EditorFondo;
        tabla.DefaultCellStyle.ForeColor = Letras;
        tabla.DefaultCellStyle.SelectionBackColor = Color.FromArgb(46, 67, 95);
        tabla.DefaultCellStyle.SelectionForeColor = Color.White;
        tabla.DefaultCellStyle.Padding = new Padding(4, 6, 4, 6);
        tabla.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(20, 29, 44);
        tabla.Columns.Add(new DataGridViewTextBoxColumn { Name = "Numero", HeaderText = "#", FillWeight = 8, MinimumWidth = 32 });
        tabla.Columns.Add(new DataGridViewTextBoxColumn { Name = "Token", HeaderText = "Token", FillWeight = 23, MinimumWidth = 85 });
        tabla.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tipo", HeaderText = "Tipo", FillWeight = 17, MinimumWidth = 72 });
        tabla.Columns.Add(new DataGridViewTextBoxColumn { Name = "Significado", HeaderText = "Significado (ES)", FillWeight = 34, MinimumWidth = 138 });
        tabla.Columns.Add(new DataGridViewTextBoxColumn { Name = "Estado", HeaderText = "Estado", FillWeight = 18, MinimumWidth = 88 });
        tabla.SelectionChanged += (_, _) => MostrarDetalle();
        tabla.CellDoubleClick += (_, _) => AplicarSugerencia();
    }

    // Inicia la ortografía o explica por qué no se pudo cargar el diccionario.
    private async Task PrepararDiccionarioAsync()
    {
        botonDiccionario.Enabled = false;
        estado.Text = "Cargando diccionario francés... (la primera vez requiere internet)";
        try
        {
            await ortografia.InicializarAsync();
            estado.Text = "Diccionario francés disponible. Presiona F5 para analizar.";
            await AnalizarAsync();
        }
        catch (Exception ex)
        {
            estado.Text = "No se pudo cargar el diccionario: " + ex.Message;
            MessageBox.Show(this,
                "El analizador léxico funciona sin conexión, pero la ortografía no se podrá verificar hasta descargar el diccionario francés.\n\n" +
                "Detalle: " + ex.Message + "\nPuedes reintentarlo con el botón Diccionario.",
                "Diccionario no disponible", MessageBoxButtons.OK, MessageBoxIcon.Information);
            await AnalizarAsync();
        }
        finally { botonDiccionario.Enabled = true; }
    }

    // Añade el significado a cada token y revisa ortografía si es una palabra.
    // Está separado del botón de Analizar para que el código sea más legible.
    private TokenLexico CompletarToken(TokenLexico token)
    {
        string significado = ServicioSignificados.ObtenerLocal(token.Lexema, token.Tipo);
        if (token.Tipo != "PALABRA") return token with { Significado = significado };

        var revision = ortografia.Revisar(token.Lexema);
        string estadoPalabra = !ortografia.Disponible ? "No verificado" :
                               revision.Correcta ? "Reconocido" : "Revisar";
        return token with
        {
            Estado = estadoPalabra,
            Sugerencia = revision.Sugerencia,
            Explicacion = revision.Detalle,
            Significado = significado
        };
    }

    // Ejecuta el análisis en segundo plano para no congelar la ventana.
    private async Task AnalizarAsync()
    {
        string texto = editor.Text;
        botonAnalizar.Enabled = false;
        estado.Text = "Analizando texto francés...";
        try
        {
            // Separa tokens y añade ortografía y significados sin bloquear la ventana.
            List<TokenLexico> nuevos = await Task.Run(() =>
                AnalizadorLexico.Tokenizar(texto).Select(CompletarToken).ToList());
            if (texto != editor.Text)
            {
                estado.Text = "El texto cambió durante el análisis. Presiona F5 otra vez.";
                return;
            }
            tokens = nuevos;
            alertasGramaticales.Clear(); // La revisión gramatical anterior deja de ser válida al reanalizar.
            RellenarTabla();
            ColorearEditor();
            int errores = tokens.Count(t => t.Estado is "Revisar" or "Error léxico");
            estado.Text = $"Análisis terminado: {tokens.Count} tokens, {errores} elementos por revisar. " +
                          (ortografia.Disponible ? "Diccionario francés activo." : "Ortografía no verificada.");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error de análisis", MessageBoxButtons.OK, MessageBoxIcon.Error);
            estado.Text = "Ocurrió un error. Revisa los detalles e inténtalo de nuevo.";
        }
        finally { botonAnalizar.Enabled = true; }
    }

    // Muestra tokens y errores gramaticales; actualiza el resumen.
    private void RellenarTabla()
    {
        tabla.Rows.Clear();
        foreach (TokenLexico token in tokens)
            AgregarFila(token);
        foreach (AlertaGramatical alerta in alertasGramaticales)
        {
            string fragmento = alerta.Posicion >= 0 && alerta.Posicion + alerta.Longitud <= editor.Text.Length
                ? editor.Text.Substring(alerta.Posicion, alerta.Longitud) : "[fragmento]";
            AgregarFila(new TokenLexico(fragmento, "GRAMÁTICA", alerta.Posicion, alerta.Longitud,
                "Revisar", alerta.Sugerencia, alerta.Mensaje));
        }
        if (tabla.Rows.Count > 0) tabla.ClearSelection();
        resumen.Text = $"{tokens.Count} tokens    •    {tokens.Count(t => t.Estado == "Revisar")} alertas ortográficas";
    }

    // Agrega un token a la tabla y colorea su estado.
    private void AgregarFila(TokenLexico token)
    {
        int indice = tabla.Rows.Add(tabla.Rows.Count + 1, token.Lexema, token.Tipo,
            string.IsNullOrWhiteSpace(token.Significado) ? "—" : token.Significado, token.Estado);
        var fila = tabla.Rows[indice];
        fila.Tag = token;
        fila.Cells[3].ToolTipText = string.IsNullOrWhiteSpace(token.Significado)
            ? "No hay traducción en el vocabulario integrado. Selecciona la palabra y pulsa Traducir palabra."
            : token.Significado;
        if (token.Estado is "Revisar" or "Error léxico")
            fila.Cells[4].Style.ForeColor = Rojo;
        else if (token.Estado == "Reconocido")
            fila.Cells[4].Style.ForeColor = Verde;
        else
            fila.Cells[4].Style.ForeColor = Apagado;
    }

    // Resalta palabras, cadenas, números, operadores y errores sin cambiar el texto.
    private void ColorearEditor()
    {
        int cursor = editor.SelectionStart;
        int seleccion = editor.SelectionLength;
        editor.SuspendLayout();
        try
        {
            editor.SelectAll();
            editor.SelectionColor = Letras;
            editor.SelectionBackColor = EditorFondo;
            foreach (var token in tokens)
            {
                if (token.Posicion < 0 || token.Posicion + token.Longitud > editor.TextLength) continue;
                editor.Select(token.Posicion, token.Longitud);
                editor.SelectionColor = token.Estado is "Revisar" or "Error léxico" ? Rojo :
                                        token.Tipo == "NÚMERO" ? Violeta :
                                        token.Tipo == "CADENA" ? Color.FromArgb(245, 198, 125) :
                                        token.Tipo == "OPERADOR" ? Color.FromArgb(139, 185, 255) :
                                        token.Tipo == "SIGNO" ? Apagado :
                                        token.Estado == "No verificado" ? Letras : Verde;
            }
            foreach (var alerta in alertasGramaticales)
            {
                if (alerta.Posicion < 0 || alerta.Longitud < 1 || alerta.Posicion + alerta.Longitud > editor.TextLength) continue;
                editor.Select(alerta.Posicion, alerta.Longitud);
                editor.SelectionBackColor = Color.FromArgb(67, 41, 76);
            }
            editor.Select(Math.Min(cursor, editor.TextLength),
                          Math.Min(seleccion, Math.Max(0, editor.TextLength - Math.Min(cursor, editor.TextLength))));
        }
        finally { editor.ResumeLayout(); }
    }

    // Explica el token que el usuario selecciona en la tabla.
    private void MostrarDetalle()
    {
        if (tabla.SelectedRows.Count == 0 || tabla.SelectedRows[0].Tag is not TokenLexico token)
        {
            detalle.Text = "Selecciona una fila para ver la clasificación, el estado y las posibles correcciones.";
            return;
        }
        string significado = string.IsNullOrWhiteSpace(token.Significado)
            ? token.Tipo == "PALABRA"
                ? "Sin traducción local. Selecciona «Traducir palabra» para consultar internet."
                : "No aplica."
            : token.Significado;
        string significadoSugerido = "";
        if (token.Tipo == "PALABRA" && string.IsNullOrWhiteSpace(token.Significado) &&
            !string.IsNullOrWhiteSpace(token.Sugerencia))
        {
            string propuesta = ServicioSignificados.ObtenerLocal(token.Sugerencia, "PALABRA");
            if (!string.IsNullOrWhiteSpace(propuesta))
                significadoSugerido = $"\nSi buscabas «{token.Sugerencia}», significa: {propuesta}";
        }
        detalle.Text = $"TOKEN: {token.Lexema}\n" +
                       $"TIPO: {token.Tipo}\n" +
                       $"SIGNIFICADO EN ESPAÑOL: {significado}\n" +
                       $"POSICIÓN: {token.Posicion + 1}\n" +
                       $"ESTADO: {token.Estado}\n\n" +
                       (string.IsNullOrWhiteSpace(token.Explicacion) ? "Token reconocido por las reglas léxicas." : token.Explicacion) +
                       (string.IsNullOrWhiteSpace(token.Sugerencia) ? "" : $"\n\nSUGERENCIA: {token.Sugerencia}\nUsa «Aplicar sugerencia» para reemplazarlo.") +
                       significadoSugerido;
    }

    // Comprueba que la palabra siga en el mismo lugar antes de modificarla.
    // Evita aplicar sugerencias a texto que el usuario cambió después de analizar.
    private bool TokenSigueEnEditor(TokenLexico token)
    {
        return token.Posicion >= 0 &&
               token.Posicion + token.Longitud <= editor.TextLength &&
               editor.Text.Substring(token.Posicion, token.Longitud) == token.Lexema;
    }

    // Traduce únicamente la palabra seleccionada y solo si el usuario lo permite.
    private async Task TraducirSeleccionAsync()
    {
        if (tabla.SelectedRows.Count == 0 || tabla.SelectedRows[0].Tag is not TokenLexico token ||
            token.Tipo != "PALABRA")
        {
            MessageBox.Show(this, "Selecciona en la tabla una palabra francesa para traducirla.",
                "Seleccionar palabra", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!TokenSigueEnEditor(token))
        {
            MessageBox.Show(this, "El texto cambió desde el análisis. Presiona F5 otra vez.",
                "Actualizar análisis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!string.IsNullOrWhiteSpace(token.Significado))
        {
            MostrarDetalle();
            estado.Text = "La traducción ya aparece en la tabla y en el detalle.";
            return;
        }
        if (!autorizaTraduccionEnLinea)
        {
            var permiso = MessageBox.Show(this,
                "Esta opción consulta MyMemory mediante internet y envía ÚNICAMENTE la palabra seleccionada, " +
                "no todo el texto del editor.\n\nEs un servicio externo gratuito que puede tener límites y ofrecer " +
                "traducciones aproximadas.\n\n¿Quieres consultar la traducción?",
                "Permiso para traducir en línea", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (permiso != DialogResult.Yes) return;
            autorizaTraduccionEnLinea = true;
        }
        botonTraducir.Enabled = false;
        estado.Text = $"Buscando el significado de «{token.Lexema}»...";
        try
        {
            string significado = await ServicioSignificados.ConsultarEnLineaAsync(token.Lexema);
            if (tabla.SelectedRows.Count > 0 && tabla.SelectedRows[0].Tag is TokenLexico actual &&
                actual.Posicion == token.Posicion && actual.Lexema == token.Lexema &&
                TokenSigueEnEditor(token))
            {
                TokenLexico actualizado = actual with { Significado = significado + " (consulta en línea)" };
                DataGridViewRow fila = tabla.SelectedRows[0];
                fila.Tag = actualizado;
                fila.Cells[3].Value = actualizado.Significado;
                fila.Cells[3].ToolTipText = actualizado.Significado;
                for (int i = 0; i < tokens.Count; i++)
                    if (tokens[i].Posicion == token.Posicion && tokens[i].Lexema == token.Lexema)
                        tokens[i] = actualizado;
                MostrarDetalle();
                estado.Text = $"Traducción consultada para «{token.Lexema}».";
            }
            else
                estado.Text = "El texto o la selección cambió; vuelve a seleccionar la palabra.";
        }
        catch (Exception ex)
        {
            estado.Text = "No se encontró una traducción en línea. El análisis sigue funcionando.";
            MessageBox.Show(this,
                "No fue posible consultar la traducción. Puedes intentarlo de nuevo o revisar Larousse/PONS.\n\n" + ex.Message,
                "Traducción no disponible", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally { botonTraducir.Enabled = true; }
    }

    // Reemplaza en el editor la palabra seleccionada por la sugerencia disponible.
    private void AplicarSugerencia()
    {
        if (tabla.SelectedRows.Count == 0 || tabla.SelectedRows[0].Tag is not TokenLexico token ||
            string.IsNullOrEmpty(token.Sugerencia))
        {
            MessageBox.Show(this, "Selecciona una fila que tenga una sugerencia disponible.",
                "Sin sugerencia", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!TokenSigueEnEditor(token))
        {
            MessageBox.Show(this, "El texto cambió desde el último análisis. Vuelve a analizar con F5.",
                "Actualizar análisis", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        editor.Select(token.Posicion, token.Longitud);
        editor.SelectedText = token.Sugerencia;
        editor.Focus();
        _ = AnalizarAsync();
    }

    // Revisa la gramática con permiso del usuario y marca posibles errores.
    private async Task RevisarGramaticaAsync()
    {
        if (string.IsNullOrWhiteSpace(editor.Text)) return;
        var confirmar = MessageBox.Show(this,
            "La revisión gramatical usa el servicio público LanguageTool.\n\n" +
            "Para realizarla se enviará el texto que escribiste a ese servicio externo a través de internet. " +
            "La revisión léxica y ortográfica no envía tus oraciones.\n\n¿Quieres continuar?",
            "Permiso para enviar texto", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirmar != DialogResult.Yes) return;

        string copia = editor.Text;
        botonGramatica.Enabled = false;
        estado.Text = "Consultando reglas gramaticales francesas...";
        try
        {
            var nuevas = await ServicioGramatical.RevisarAsync(copia);
            if (editor.Text != copia)
            {
                estado.Text = "Cambiaste el texto. Revisa la gramática de nuevo.";
                return;
            }
            alertasGramaticales = nuevas;
            RellenarTabla();
            ColorearEditor();
            estado.Text = $"Revisión gramatical finalizada: {nuevas.Count} observaciones. " +
                          "Mira las filas de tipo GRAMÁTICA.";
        }
        catch (Exception ex)
        {
            estado.Text = "No se completó la revisión gramatical. El análisis léxico sigue funcionando.";
            MessageBox.Show(this,
                "LanguageTool no respondió o rechazó la solicitud. El servicio público necesita internet y tiene límites de uso.\n\n" + ex.Message,
                "Revisión gramatical no disponible", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally { botonGramatica.Enabled = true; }
    }

    // Guarda el texto, los tokens y las alertas en un informe .txt.
    private void Exportar()
    {
        using var dialogo = new SaveFileDialog
        {
            Filter = "Archivos de texto (*.txt)|*.txt",
            FileName = "Informe_LexiFR.txt",
            Title = "Guardar informe de tokens"
        };
        if (dialogo.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("LEXIFR — INFORME DE ANÁLISIS LÉXICO EN FRANCÉS");
            sb.AppendLine("Fecha: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
            sb.AppendLine("----------------------------------------------------");
            sb.AppendLine("TEXTO ORIGINAL:");
            sb.AppendLine(editor.Text);
            sb.AppendLine("TABLA DE TOKENS:");
            sb.AppendLine("Nº | LEXEMA | TIPO | SIGNIFICADO (ES) | POSICIÓN | ESTADO | SUGERENCIA");
            int n = 0;
            foreach (var t in tokens)
                sb.AppendLine($"{++n} | {t.Lexema} | {t.Tipo} | {t.Significado} | {t.Posicion + 1} | {t.Estado} | {t.Sugerencia}");
            sb.AppendLine("\nOBSERVACIONES GRAMATICALES:");
            if (alertasGramaticales.Count == 0) sb.AppendLine("Sin observaciones registradas (puede no haberse ejecutado la revisión).");
            foreach (var a in alertasGramaticales)
                sb.AppendLine($"Posición {a.Posicion + 1}: {a.Mensaje} | Sugerencia: {a.Sugerencia}");
            sb.AppendLine("\nNOTA: Los significados del vocabulario integrado son orientativos y dependen del contexto.");
            sb.AppendLine("Las traducciones en línea se consultaron solamente al pulsar Traducir palabra con autorización.");
            sb.AppendLine("Los diccionarios y correctores pueden producir falsos positivos. El análisis léxico no equivale a la gramática completa.");
            File.WriteAllText(dialogo.FileName, sb.ToString(), Encoding.UTF8);
            estado.Text = "Informe guardado: " + dialogo.FileName;
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "No se pudo guardar el archivo: " + ex.Message,
                "Error al exportar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // Atajos: F5 analiza; Ctrl+S exporta el informe.
    private async void AtajosTeclado(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            if (botonAnalizar.Enabled) await AnalizarAsync();
        }
        else if (e.Control && e.KeyCode == Keys.S)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            Exportar();
        }
    }
}
