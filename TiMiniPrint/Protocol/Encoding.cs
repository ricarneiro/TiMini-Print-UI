namespace TiMiniPrint.Protocol;

internal static class Encoding
{
    private static byte[] PackLine(int[] line, bool lsbFirst)
    {
        int byteCount = (line.Length + 7) / 8;
        byte[] result = new byte[byteCount];
        for (int i = 0; i < byteCount; i++)
        {
            byte value = 0;
            for (int b = 0; b < 8; b++)
            {
                int idx = i * 8 + b;
                if (idx < line.Length && line[idx] != 0)
                    value |= lsbFirst ? (byte)(1 << b) : (byte)(1 << (7 - b));
            }
            result[i] = value;
        }
        return result;
    }

    public static byte[] BuildLinePackets(int[] pixels, int width, int speed, bool lsbFirst, bool newFormat)
    {
        int height = pixels.Length / width;
        using var buf = new MemoryStream();
        for (int row = 0; row < height; row++)
        {
            byte[] raw = PackLine(pixels.AsSpan(row * width, width).ToArray(), lsbFirst);
            byte[] data = Commands.MakePacket(0xA2, raw, newFormat);
            buf.Write(data, 0, data.Length);
            if ((row + 1) % 200 == 0)
            {
                byte[] feed = Commands.FeedPaperCmd(speed, newFormat);
                buf.Write(feed, 0, feed.Length);
            }
        }
        return buf.ToArray();
    }
}
