namespace OdbLink.Core;

/// <summary>A byte connection to the adapter.</summary>
public interface IAdapterLink : IDisposable
{
    /// <summary>
    /// Returns 0 or throws when the connection has closed. Dispose must make
    /// a waiting read end.
    /// </summary>
    Task<int> ReadAsync(byte[] buffer);

    Task WriteAsync(byte[] data);
}
