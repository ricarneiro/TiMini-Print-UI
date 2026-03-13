using Docnet.Core;
using Docnet.Core.Models;

namespace TiMiniPrint.Rendering;

internal static class PdfRenderer
{
    public static List<(int[] Pixels, int Width)> Render(
        string pdfPath,
        int    targetWidth,
        int    devDpi,
        int    pageGapPx)
    {
        if (targetWidth <= 0) targetWidth = 384;

        using var docReader = DocLib.Instance.GetDocReader(pdfPath, new PageDimensions(targetWidth, targetWidth * 20));
        int pageCount = docReader.GetPageCount();
        var result = new List<(int[] Pixels, int Width)>();

        for (int i = 0; i < pageCount; i++)
        {
            using var pageReader = docReader.GetPageReader(i);
            int w = pageReader.GetPageWidth();
            int h = pageReader.GetPageHeight();
            byte[] bgra = pageReader.GetImage(); 

            var gray = new float[w * h];
            for (int px = 0; px < w * h; px++)
            {
                int idx = px * 4;
                if (idx + 3 >= bgra.Length) break;
                float a = bgra[idx + 3] / 255f;
                float r = bgra[idx + 2] * a + 255f * (1f - a);
                float g = bgra[idx + 1] * a + 255f * (1f - a);
                float b = bgra[idx] * a + 255f * (1f - a);
                gray[px] = 0.299f * r + 0.587f * g + 0.114f * b;
            }

            // Trim APENAS no fundo
            int bottom = h - 1;
            bool found = false;
            for (int y = h - 1; y >= 0 && !found; y--)
                for (int x = 0; x < w; x++)
                    if (gray[y * w + x] < 240) { bottom = y; found = true; break; }

            int newH = bottom + 1;
            if (newH < h && newH > 0)
            {
                float[] cropped = new float[w * newH];
                Array.Copy(gray, 0, cropped, 0, w * newH);
                gray = cropped;
                h = newH;
            }

            if (w != targetWidth)
            {
                (gray, h) = ImageProcessor.ResizeToWidth(gray, w, h, targetWidth);
                w = targetWidth;
            }

            int[] pixels = ImageProcessor.Threshold(gray, w, h);
            
            // Adicionar margem de segurança no topo para proteger a primeira linha
            int padding = 40;
            int[] finalPixels = new int[w * (h + padding)];
            Array.Copy(pixels, 0, finalPixels, w * padding, pixels.Length);

            result.Add((finalPixels, w));
        }
        return result;
    }
}
