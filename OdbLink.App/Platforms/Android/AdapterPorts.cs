using Android.Bluetooth;
using Android.Content;
using Java.Util;
using OdbLink.Core;

namespace OdbLink.App;

public static partial class AdapterPorts
{
    // The standard Bluetooth ID for a serial port service.
    private static readonly UUID SerialPortService =
        UUID.FromString("00001101-0000-1000-8000-00805F9B34FB")!;

    public static partial async Task<IReadOnlyList<AdapterPort>> ListAsync()
    {
        BluetoothAdapter adapter = await GetBluetoothAsync();
        return (adapter.BondedDevices ?? [])
            .Select(d => new AdapterPort(d.Name ?? d.Address!, d.Address!))
            .OrderBy(p => p.Name).ToList();
    }

    public static partial async Task<IAdapterLink> OpenAsync(AdapterPort port)
    {
        BluetoothAdapter adapter = await GetBluetoothAsync();
        BluetoothDevice device = adapter.GetRemoteDevice(port.Address)!;
        BluetoothSocket socket =
            device.CreateRfcommSocketToServiceRecord(SerialPortService)!;
        try
        {
            await socket.ConnectAsync();
        }
        catch
        {
            socket.Dispose();
            throw;
        }
        return new BluetoothLink(socket);
    }

    private static async Task<BluetoothAdapter> GetBluetoothAsync()
    {
        // Android 12 and later ask the user for this permission.
        if (OperatingSystem.IsAndroidVersionAtLeast(31) &&
            await Permissions.RequestAsync<Permissions.Bluetooth>()
                != PermissionStatus.Granted)
            throw new InvalidOperationException(
                "Allow the Nearby devices permission to use the adapter.");

        var manager = (BluetoothManager?)Android.App.Application.Context
            .GetSystemService(Context.BluetoothService);
        if (manager?.Adapter is not { IsEnabled: true } adapter)
            throw new InvalidOperationException("Turn on Bluetooth first.");
        return adapter;
    }

    private sealed class BluetoothLink(BluetoothSocket socket) : IAdapterLink
    {
        public Task<int> ReadAsync(byte[] buffer) =>
            socket.InputStream!.ReadAsync(buffer, 0, buffer.Length);

        public Task WriteAsync(byte[] data) =>
            socket.OutputStream!.WriteAsync(data, 0, data.Length);

        // Closing the socket makes a waiting read throw.
        public void Dispose() => socket.Close();
    }
}
