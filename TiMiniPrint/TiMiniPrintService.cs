using TiMiniPrint.Protocol;
using TiMiniPrint.Rendering;
using TiMiniPrint.Transport;

namespace TiMiniPrint;

public static class TiMiniPrintService
{
    public static async Task<PrintResult> PrintPdfAsync(
        string                pdfPath,
        string                deviceName,
        IReadOnlyList<string> knownPrefixes,
        int                   targetWidth = 384,
        int                   devDpi      = 200,
        int                   speed       = 33,
        int                   energy      = 8000,
        int                   blackening  = 3,
        bool                  compress    = false, 
        bool                  lsbFirst    = true,
        bool                  newFormat   = false,
        int                   mtu         = 20,    
        int                   intervalMs  = 0,
        IProgress<string>?    progress    = null,
        System.Text.StringBuilder? log     = null,
        CancellationToken     ct          = default)
    {
        var localLog = log ?? new System.Text.StringBuilder();
        try 
        {
            progress?.Report("Renderizando...");
            var pages = PdfRenderer.Render(pdfPath, targetWidth, devDpi, pageGapPx: 0);
            if (pages.Count == 0) return PrintResult.CreateFailure("PDF vazio.");

            var (pixels, width) = pages[0];
            int height = pixels.Length / width;

            // 1. Criar lista de comandos (segue a mesma sequência do Python build_job)
            var packets = new List<byte[]>();
            packets.Add(Commands.BlackeningCmd(blackening, newFormat));
            packets.Add(Commands.EnergyCmd(energy, newFormat));
            packets.Add(Commands.PrintModeCmd(false, newFormat));
            packets.Add(Commands.FeedPaperCmd(speed, newFormat));

            // 2. Imagem (Cada linha = 1 pacote; feed a cada 200 linhas como no Python)
            int widthBytes = width / 8;
            for (int row = 0; row < height; row++) {
                byte[] raw = new byte[widthBytes];
                for (int i = 0; i < widthBytes; i++) {
                    byte val = 0;
                    for (int b = 0; b < 8; b++) {
                        if (pixels[row * width + i * 8 + b] != 0)
                            val |= lsbFirst ? (byte)(1 << b) : (byte)(1 << (7 - b));
                    }
                    raw[i] = val;
                }
                packets.Add(Commands.MakePacket(0xA2, raw, newFormat));
                if ((row + 1) % 200 == 0)
                    packets.Add(Commands.FeedPaperCmd(speed, newFormat));
            }

            // 3. Finalização (segue Python: feed, paper×2, feed, dev_state)
            const int feedPadding = 12;
            packets.Add(Commands.FeedPaperCmd(feedPadding, newFormat));
            packets.Add(Commands.PaperCmd(devDpi, newFormat));
            packets.Add(Commands.PaperCmd(devDpi, newFormat));
            packets.Add(Commands.FeedPaperCmd(feedPadding, newFormat));
            packets.Add(Commands.DevStateCmd(newFormat));

            await BluetoothTransport.SendPacketsAsync(deviceName, packets, progress, localLog, ct);
            return PrintResult.CreateSuccess("Sucesso.");
        }
        catch (Exception ex) { return PrintResult.CreateFailure(ex.Message); }
    }

    public static Task<PrintResult> PrintAsync(PrintRequest request, IProgress<string>? progress = null, System.Text.StringBuilder? log = null, CancellationToken ct = default)
    {
        return PrintPdfAsync(request.PdfPath, request.DeviceName, request.KnownPrefixes, request.TargetWidth, request.DevDpi, request.Speed, request.Energy, request.Blackening, request.Compress, request.LsbFirst, request.NewFormat, request.Mtu, request.IntervalMs, progress, log, ct);
    }
}
