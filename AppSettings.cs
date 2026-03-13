using System.IO;
using System.Text.Json;

namespace TiMiniEditor;

/// <summary>
/// Configurações persistidas em appsettings.json na pasta do executável.
/// </summary>
public class AppSettings
{
    /// <summary>Caminho para o executável python.exe</summary>
    public string PythonPath { get; set; } = "python3";

    /// <summary>Caminho para o script timiniprint.py</summary>
    public string TiMiniScriptPath { get; set; } = @"timiniprint\timiniprint.py";

    /// <summary>Nome do dispositivo Bluetooth (opcional)</summary>
    public string BluetoothName { get; set; } = "";

    /// <summary>
    /// Quando true, usa o script Python (timiniprint.py) para imprimir.
    /// Quando false, usa o backend nativo C# (TiMiniPrint.NativePrintBackend).
    /// </summary>
    public bool UsePythonBackend { get; set; } = true;

    public AppSettings Clone() => new()
    {
        PythonPath       = PythonPath,
        TiMiniScriptPath = TiMiniScriptPath,
        BluetoothName    = BluetoothName,
        UsePythonBackend = UsePythonBackend
    };

    // Caminho do arquivo de configurações (mesmo diretório do executável)
    private static readonly string SettingsFilePath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "appsettings.json"
    );

    /// <summary>Carrega as configurações do arquivo JSON. Retorna padrões se não existir.</summary>
    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch
        {
            // Em caso de erro, retorna configurações padrão
        }
        return new AppSettings();
    }

    /// <summary>Salva as configurações no arquivo JSON.</summary>
    public void Save()
    {
        try
        {
            var options = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Erro ao salvar configurações: {ex.Message}", ex);
        }
    }
}
