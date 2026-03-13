using TiMiniPrint.Protocol;
using TiMiniPrint.Rendering;
using TiMiniPrint.Transport;

namespace TiMiniPrint.Protocol;

internal static class JobBuilder
{
    public static byte[] BuildJob(
        int[] pixels,
        int   width,
        int   speed,
        int   energy,
        int   blackening,
        bool  compress,
        bool  lsbFirst,
        bool  newFormat,
        int   devDpi)
    {
        using var buf = new MemoryStream();
        void W(byte[] b) => buf.Write(b, 0, b.Length);

        // SEQUÊNCIA DE INICIALIZAÇÃO MX06
        W(Commands.DevStateCmd(newFormat));
        W(Commands.PaperCmd(devDpi, newFormat));
        W(Commands.BlackeningCmd(blackening, newFormat));
        W(Commands.EnergyCmd(energy, newFormat));
        W(Commands.PrintModeCmd(isText: false, newFormat));
        
        // Espaçamento inicial (Motor)
        W(Commands.FeedPaperCmd(speed, newFormat));
        
        // DADOS DA IMAGEM (Linha por Linha via Encoding)
        W(Encoding.BuildLinePackets(pixels, width, speed, lsbFirst, newFormat));
        
        // FINALIZAÇÃO
        W(Commands.FeedPaperCmd(speed, newFormat));
        W(Commands.FeedPaperCmd(30, newFormat));
        W(Commands.DevStateCmd(newFormat));

        return buf.ToArray();
    }
}
