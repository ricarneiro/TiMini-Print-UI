namespace TiMiniPrint;

public class NativePrintBackend : IThermalPrinter
{
    public async Task<PrintResult> PrintAsync(PrintRequest request, CancellationToken ct = default)
    {
        return await TiMiniPrintService.PrintPdfAsync(
            request.PdfPath,
            request.DeviceName,
            request.KnownPrefixes,
            request.TargetWidth,
            request.DevDpi,
            request.Speed,
            request.Energy,
            request.Blackening,
            request.Compress,
            request.LsbFirst,
            request.NewFormat,
            request.Mtu,
            request.IntervalMs,
            request.Progress,
            null,
            ct);
    }
}
