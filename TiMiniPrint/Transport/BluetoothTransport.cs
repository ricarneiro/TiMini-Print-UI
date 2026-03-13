using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage.Streams;

namespace TiMiniPrint.Transport;

internal static class BluetoothTransport
{
    public static async Task SendPacketsAsync(
        string                deviceName,
        List<byte[]>          packets,
        IProgress<string>?    progress,
        System.Text.StringBuilder log,
        CancellationToken     ct)
    {
        var selector = BluetoothLEDevice.GetDeviceSelector();
        var infos = await DeviceInformation.FindAllAsync(selector).AsTask(ct);
        BluetoothLEDevice? device = null;
        foreach (var info in infos) {
            if (info.Name.Contains(deviceName, StringComparison.OrdinalIgnoreCase)) {
                device = await BluetoothLEDevice.FromIdAsync(info.Id).AsTask(ct);
                break;
            }
        }
        if (device == null) throw new Exception("Impressora não encontrada.");

        try {
            var servs = await device.GetGattServicesAsync(BluetoothCacheMode.Cached);
            GattCharacteristic? chr = null;
            foreach (var s in servs.Services) {
                if (s.Uuid.ToString().Contains("1800") || s.Uuid.ToString().Contains("1801")) continue;
                var chs = await s.GetCharacteristicsAsync(BluetoothCacheMode.Cached);
                foreach (var c in chs.Characteristics) {
                    if (c.CharacteristicProperties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse) ||
                        c.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write)) { chr = c; break; }
                }
                if (chr != null) break;
            }

            if (chr == null) throw new Exception("Característica não encontrada.");
            
            await Task.Delay(500, ct); // Estabilização

            for (int i = 0; i < packets.Count; i++) {
                ct.ThrowIfCancellationRequested();
                using var writer = new DataWriter();
                writer.WriteBytes(packets[i]);
                
                // Envia o comando INTEIRO (Atômico)
                await chr.WriteValueAsync(writer.DetachBuffer(), GattWriteOption.WriteWithoutResponse);
                
                // Delay entre linhas para não estourar o buffer (30ms é seguro)
                await Task.Delay(30, ct);

                if (i % 20 == 0) progress?.Report($"Enviando... {(int)(100.0 * i / packets.Count)}%");
            }
        } finally { device?.Dispose(); }
    }
}
