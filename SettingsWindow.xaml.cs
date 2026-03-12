using Microsoft.Win32;
using System.Windows;

namespace TiMiniEditor;

/// <summary>
/// Janela modal de configurações do TiMini Editor.
/// </summary>
public partial class SettingsWindow : Window
{
    /// <summary>Configurações editadas (disponível após ShowDialog == true)</summary>
    public AppSettings Settings { get; private set; }

    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        Settings = new AppSettings
        {
            PythonPath      = settings.PythonPath,
            TiMiniScriptPath = settings.TiMiniScriptPath,
            BluetoothName   = settings.BluetoothName
        };
        // Preenche os campos com os valores atuais
        TxtPythonPath.Text  = Settings.PythonPath;
        TxtScriptPath.Text  = Settings.TiMiniScriptPath;
        TxtBluetooth.Text   = Settings.BluetoothName;
    }

    // Abre diálogo para escolher python.exe
    private void BtnPythonBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title  = "Selecione o python.exe",
            Filter = "Executáveis (*.exe)|*.exe|Todos (*.*)|*.*",
            FileName = "python.exe"
        };
        if (dlg.ShowDialog() == true)
            TxtPythonPath.Text = dlg.FileName;
    }

    // Abre diálogo para escolher timiniprint.py
    private void BtnScriptBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Title  = "Selecione o timiniprint.py",
            Filter = "Scripts Python (*.py)|*.py|Todos (*.*)|*.*",
            FileName = "timiniprint.py"
        };
        if (dlg.ShowDialog() == true)
            TxtScriptPath.Text = dlg.FileName;
    }

    private void BtnOk_Click(object sender, RoutedEventArgs e)
    {
        Settings.PythonPath       = TxtPythonPath.Text.Trim();
        Settings.TiMiniScriptPath = TxtScriptPath.Text.Trim();
        Settings.BluetoothName    = TxtBluetooth.Text.Trim();
        DialogResult = true;
        Close();
    }

    private void BtnCancelar_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
