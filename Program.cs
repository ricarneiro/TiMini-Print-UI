using Avalonia;

namespace TiMiniEditor;

/// <summary>
/// Ponto de entrada do aplicativo Avalonia.
/// </summary>
internal sealed class Program
{
    // STAThread necessário para diálogos de arquivo no Windows
    [System.STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .LogToTrace();
}
