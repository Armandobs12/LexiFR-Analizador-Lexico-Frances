namespace LexiFR.VisualStudio;

// Punto de entrada de la aplicación: abre la ventana principal.
internal static class Program
{
    [STAThread]
    // Prepara Windows Forms y mantiene la ventana abierta.
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new VentanaPrincipal());
    }
}
