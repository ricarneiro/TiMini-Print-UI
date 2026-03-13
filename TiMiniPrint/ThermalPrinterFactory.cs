namespace TiMiniPrint;

public static class ThermalPrinterFactory
{
    public static IThermalPrinter Create(bool usePython, string pythonPath, string scriptPath)
    {
        if (usePython)
            return new PythonPrintBackend(pythonPath, scriptPath);
        else
            return new NativePrintBackend();
    }
}
