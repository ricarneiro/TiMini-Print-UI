using System.Diagnostics;

namespace TiMiniPrint;

public class PythonPrintBackend : IThermalPrinter
{
    private readonly string _pythonPath;
    private readonly string _scriptPath;

    public PythonPrintBackend(string pythonPath, string scriptPath)
    {
        _pythonPath = pythonPath;
        _scriptPath = scriptPath;
    }

    public async Task<PrintResult> PrintAsync(PrintRequest request, CancellationToken ct = default)
    {
        if (!File.Exists(_pythonPath))
            return PrintResult.CreateFailure($"Python não encontrado em: {_pythonPath}");
        if (!File.Exists(_scriptPath))
            return PrintResult.CreateFailure($"Script não encontrado em: {_scriptPath}");

        var args = new List<string>
        {
            _scriptPath,
            "print",
            request.PdfPath,
            "--device", request.DeviceName,
            "--speed", request.Speed.ToString(),
            "--energy", request.Energy.ToString(),
            "--blackening", request.Blackening.ToString(),
            "--mtu", request.Mtu.ToString(),
            "--interval", request.IntervalMs.ToString()
        };

        if (request.NewFormat) args.Add("--new-format");
        if (request.LsbFirst) args.Add("--lsb-first");
        if (!request.Compress) args.Add("--no-compress");

        var startInfo = new ProcessStartInfo
        {
            FileName = _pythonPath,
            Arguments = string.Join(" ", args.Select(a => $"\"{a}\"")),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(startInfo);
            if (process == null) return PrintResult.CreateFailure("Falha ao iniciar processo Python.");

            string stdout = await process.StandardOutput.ReadToEndAsync(ct);
            string stderr = await process.StandardError.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            return new PrintResult
            {
                Success = process.ExitCode == 0,
                ExitCode = process.ExitCode,
                Stdout = stdout,
                Stderr = stderr
            };
        }
        catch (Exception ex)
        {
            return PrintResult.CreateFailure(ex.Message);
        }
    }
}
