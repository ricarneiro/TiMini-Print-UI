using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace TiMiniEditor;

public partial class SettingsWindow : Window
{
    public AppSettings Settings { get; private set; }

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        Settings = settings.Clone();
        TxtPythonPath.Text    = Settings.PythonPath;
        TxtScriptPath.Text    = Settings.TiMiniScriptPath;
        TxtBluetooth.Text     = Settings.BluetoothName;
        ChkUsePython.IsChecked = Settings.UsePythonBackend;
    }

    private async void BtnPythonBrowse_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this)!;
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Selecione o python.exe",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Executáveis") { Patterns = new[] { "*.exe", "python3", "python" } },
                new FilePickerFileType("Todos")       { Patterns = new[] { "*" } }
            }
        });
        if (files.Count > 0)
            TxtPythonPath.Text = files[0].TryGetLocalPath() ?? files[0].Path.LocalPath;
    }

    private async void BtnScriptBrowse_Click(object? sender, RoutedEventArgs e)
    {
        var topLevel = GetTopLevel(this)!;
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Selecione o timiniprint.py",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Scripts Python") { Patterns = new[] { "*.py" } },
                new FilePickerFileType("Todos")          { Patterns = new[] { "*" } }
            }
        });
        if (files.Count > 0)
            TxtScriptPath.Text = files[0].TryGetLocalPath() ?? files[0].Path.LocalPath;
    }

    private void BtnOk_Click(object? sender, RoutedEventArgs e)
    {
        Settings.PythonPath       = TxtPythonPath.Text?.Trim() ?? "";
        Settings.TiMiniScriptPath = TxtScriptPath.Text?.Trim() ?? "";
        Settings.BluetoothName    = TxtBluetooth.Text?.Trim() ?? "";
        Settings.UsePythonBackend = ChkUsePython.IsChecked == true;
        Close(true);
    }

    private void BtnCancelar_Click(object? sender, RoutedEventArgs e) => Close(false);
}
