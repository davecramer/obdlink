using System.Diagnostics;
using System.IO.Ports;
using OdbLink.Core;

namespace OdbLink.App;

public static partial class AdapterPorts
{
    public static partial Task<IReadOnlyList<AdapterPort>> ListAsync() =>
        Task.FromResult<IReadOnlyList<AdapterPort>>(
            SerialPort.GetPortNames().Distinct().Order()
                .Select(name => new AdapterPort(name, name)).ToList());

    // Opening a Bluetooth COM port waits for the device to answer, so it
    // must not run on the window's thread.
    public static partial Task<IAdapterLink> OpenAsync(AdapterPort port) =>
        Task.Run(() => OpenWithRetryAsync(port.Address));

    // Windows often fails to open a Bluetooth COM port and then succeeds a
    // few seconds later, so one failure does not mean the adapter is gone.
    // A missing port is a different error, and a retry would not help.
    private static async Task<IAdapterLink> OpenWithRetryAsync(string name)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                return new SerialLink(name);
            }
            catch (IOException ex) when (
                ex is not FileNotFoundException &&
                elapsed.Elapsed < TimeSpan.FromSeconds(30))
            {
                await Task.Delay(500);
            }
        }
    }

    private sealed class SerialLink : IAdapterLink
    {
        private readonly SerialPort _port;

        public SerialLink(string name)
        {
            // 115200 is the OBDLink default. Bluetooth ports ignore it.
            _port = new SerialPort(name, 115200) { WriteTimeout = 3000 };
            try
            {
                _port.Open();
            }
            catch
            {
                _port.Dispose();
                throw;
            }
        }

        public Task<int> ReadAsync(byte[] buffer) =>
            _port.BaseStream.ReadAsync(buffer, 0, buffer.Length);

        public Task WriteAsync(byte[] data) =>
            _port.BaseStream.WriteAsync(data, 0, data.Length);

        public void Dispose() => _port.Dispose();
    }
}
