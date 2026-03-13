namespace TiMiniPrint.Rendering;

internal static class ImageProcessor
{
    // PORTA FIEL do _trim_margins_image do Python
    public static (float[] Pixels, int Width, int Height) TrimMarginsPythonStyle(
        float[] gray, int w, int h, float threshold = 245f)
    {
        if (w <= 2 || h <= 2) return (gray, w, h);

        int left = w, top = h, right = -1, bottom = -1;
        bool hasContent = false;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (gray[y * w + x] < threshold)
                {
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    if (y > bottom) bottom = y;
                    hasContent = true;
                }
            }
        }

        if (!hasContent) return (gray, w, h);

        int newW = right - left + 1;
        int newH = bottom - top + 1;

        float[] cropped = new float[newW * newH];
        for (int y = 0; y < newH; y++)
        {
            Array.Copy(gray, (top + y) * w + left, cropped, y * newW, newW);
        }

        return (cropped, newW, newH);
    }

    public static (float[] Pixels, int Height) ResizeToWidth(
        float[] gray, int srcW, int srcH, int targetW)
    {
        if (srcW == targetW) return (gray, srcH);
        double ratio = (double)targetW / srcW;
        int targetH = Math.Max(1, (int)Math.Round(srcH * ratio));
        float[] result = new float[targetW * targetH];
        double scaleX = (double)srcW / targetW;
        double scaleY = (double)srcH / targetH;

        for (int dy = 0; dy < targetH; dy++)
        {
            double sy = dy * scaleY;
            int sy0 = (int)sy;
            int sy1 = Math.Min(sy0 + 1, srcH - 1);
            float fy = (float)(sy - sy0);
            for (int dx = 0; dx < targetW; dx++)
            {
                double sx = dx * scaleX;
                int sx0 = (int)sx;
                int sx1 = Math.Min(sx0 + 1, srcW - 1);
                float fx = (float)(sx - sx0);
                float tl = gray[sy0 * srcW + sx0];
                float tr = gray[sy0 * srcW + sx1];
                float bl = gray[sy1 * srcW + sx0];
                float br = gray[sy1 * srcW + sx1];
                result[dy * targetW + dx] = tl * (1 - fx) * (1 - fy) + tr * fx * (1 - fy) + bl * (1 - fx) * fy + br * fx * fy;
            }
        }
        return (result, targetH);
    }

    public static int[] Threshold(float[] gray, int w, int h, float limit = 128f)
    {
        int[] out_ = new int[w * h];
        for (int i = 0; i < gray.Length; i++) out_[i] = gray[i] < limit ? 1 : 0;
        return out_;
    }
}
