namespace TiMiniPrint;

/// <summary>
/// Representa o resultado de uma operação de impressão, mantendo compatibilidade com o retorno do CLI Python.
/// </summary>
public class PrintResult
{
    public bool Success { get; set; }
    public int ExitCode { get; set; }
    public string Stdout { get; set; } = string.Empty;
    public string Stderr { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;

    public static PrintResult CreateSuccess(string stdout = "") => new() { Success = true, ExitCode = 0, Stdout = stdout };
    public static PrintResult CreateFailure(string error, int exitCode = 1) => new() { Success = false, ExitCode = exitCode, ErrorMessage = error };
}
