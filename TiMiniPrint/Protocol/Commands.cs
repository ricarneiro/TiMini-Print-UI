namespace TiMiniPrint.Protocol;

internal static class Commands
{
    public static byte[] MakePacket(byte cmd, byte[] payload, bool newFormat)
    {
        int    len      = payload.Length;
        byte   checksum = Crc8.Compute(payload);
        byte[] packet   = new byte[8 + len];

        packet[0] = 0x51;
        packet[1] = 0x78;
        packet[2] = cmd;
        packet[3] = 0x00;
        packet[4] = (byte)(len & 0xFF);
        packet[5] = (byte)((len >> 8) & 0xFF);
        Array.Copy(payload, 0, packet, 6, len);
        packet[6 + len] = checksum;
        packet[7 + len] = 0xFF;

        if (!newFormat) return packet;

        byte[] result = new byte[packet.Length + 1];
        result[0] = 0x12;
        Array.Copy(packet, 0, result, 1, packet.Length);
        return result;
    }

    public static byte[] BlackeningCmd(int level, bool newFormat)
    {
        level = Math.Max(1, Math.Min(5, level));
        return MakePacket(0xA4, [(byte)(0x30 + level)], newFormat);
    }

    public static byte[] EnergyCmd(int energy, bool newFormat)
    {
        if (energy <= 0) return [];
        return MakePacket(0xAF,
            [(byte)(energy & 0xFF), (byte)((energy >> 8) & 0xFF)],
            newFormat);
    }

    public static byte[] PrintModeCmd(bool isText, bool newFormat)
        => MakePacket(0xBE, [(byte)(isText ? 1 : 0)], newFormat);

    public static byte[] FeedPaperCmd(int speed, bool newFormat)
        => MakePacket(0xBD, [(byte)(speed & 0xFF)], newFormat);

    public static byte[] PaperCmd(int dpi, bool newFormat)
    {
        byte[] payload = dpi == 300 ? [0x48, 0x00] : [0x30, 0x00];
        return MakePacket(0xA1, payload, newFormat);
    }

    public static byte[] DevStateCmd(bool newFormat)
        => MakePacket(0xA3, [0x00], newFormat);
}
