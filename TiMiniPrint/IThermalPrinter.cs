namespace TiMiniPrint;

public interface IThermalPrinter
{
    Task<PrintResult> PrintAsync(PrintRequest request, CancellationToken ct = default);
}
