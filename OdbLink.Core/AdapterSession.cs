using System.Text;

namespace OdbLink.Core;

public sealed class AdapterException(string message) : Exception(message);

/// <summary>
/// Sets up an OBDLink adapter and listens to the CAN bus. It does not have
/// a way to send CAN frames.
/// </summary>
public sealed class AdapterSession : IDisposable
{
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(5);

    private readonly IAdapterLink _link;
    private readonly TimeSpan _settleTime;
    private readonly Lock _gate = new();
    private readonly StringBuilder _line = new();
    private List<string> _reply = [];
    private TaskCompletionSource<List<string>>? _pending;
    private bool _monitoring;
    private bool _disposed;

    /// <summary>Raised on the reader thread for each frame.</summary>
    public event Action<CanFrame>? FrameReceived;

    /// <summary>Raised when the adapter lost frames.</summary>
    public event Action? BufferOverflowed;

    /// <summary>Raised when listening ends without a call to Stop.</summary>
    public event Action<string>? Failed;

    public AdapterSession(IAdapterLink link, TimeSpan? settleTime = null)
    {
        _link = link;
        _settleTime = settleTime ?? TimeSpan.FromMilliseconds(500);
        _ = Task.Run(ReadLoopAsync);
    }

    public async Task StartAsync(
        BusPreset bus, IReadOnlyCollection<CanFilter> filters)
    {
        // The adapter may be listening from an earlier run. One character
        // stops it. A space is safe because an idle adapter ignores it,
        // while a carriage return would repeat the last command.
        await WriteAsync(" ");
        await Task.Delay(_settleTime);

        await SendAsync("ATZ");
        await SendExpectOkAsync("ATE0");
        await SendExpectOkAsync("ATL0");
        await SendExpectOkAsync("ATS0");
        await SendExpectOkAsync("ATH1");
        await SendExpectOkAsync($"STP {bus.Protocol}");
        if (bus.BaudRate is int baud)
            await SendExpectOkAsync($"STPBR {baud}");
        await SendExpectOkAsync("ATCAF0");
        // Mode 0 receives without acknowledging frames on the bus.
        await SendExpectOkAsync("STCMM 0");

        await SendExpectOkAsync("STFAC");
        // STM needs a pass filter. A mask of zero matches every frame.
        if (!filters.Any(f => f.Kind == FilterKind.Pass))
            await SendExpectOkAsync("STFPA 0000,0000");
        foreach (CanFilter filter in filters)
            await SendExpectOkAsync(filter.Command);

        lock (_gate) _monitoring = true;
        await WriteAsync("STM\r");
    }

    public async Task StopAsync()
    {
        Task<List<string>> stopped;
        lock (_gate)
        {
            if (!_monitoring) return;
            _monitoring = false;
            stopped = ExpectReply();
        }
        await WriteAsync(" ");
        await WaitForReplyAsync(stopped, "stop");
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _disposed = true;
            _monitoring = false;
        }
        _link.Dispose();
    }

    private async Task SendExpectOkAsync(string command)
    {
        List<string> reply = await SendAsync(command);
        if (reply.LastOrDefault() != "OK")
            throw new AdapterException(
                $"The adapter answered \"{string.Join(" ", reply)}\" " +
                $"to {command}.");
    }

    private async Task<List<string>> SendAsync(string command)
    {
        Task<List<string>> reply;
        lock (_gate) reply = ExpectReply();
        await WriteAsync(command + "\r");
        return await WaitForReplyAsync(reply, command);
    }

    private Task<List<string>> ExpectReply()
    {
        _reply = [];
        _pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        return _pending.Task;
    }

    private static async Task<List<string>> WaitForReplyAsync(
        Task<List<string>> reply, string command)
    {
        try
        {
            return await reply.WaitAsync(ReplyTimeout);
        }
        catch (TimeoutException)
        {
            throw new AdapterException(
                $"The adapter did not answer {command}.");
        }
    }

    private Task WriteAsync(string text) =>
        _link.WriteAsync(Encoding.ASCII.GetBytes(text));

    private async Task ReadLoopAsync()
    {
        string reason = "The adapter closed the connection.";
        try
        {
            var buffer = new byte[4096];
            int count;
            while ((count = await _link.ReadAsync(buffer)) > 0)
                for (int i = 0; i < count; i++)
                    await HandleCharAsync((char)buffer[i]);
        }
        catch (Exception ex)
        {
            reason = $"The connection failed: {ex.Message}";
        }

        TaskCompletionSource<List<string>>? pending;
        bool report;
        lock (_gate)
        {
            pending = _pending;
            _pending = null;
            report = _monitoring && !_disposed;
            _monitoring = false;
        }
        pending?.TrySetException(new AdapterException(reason));
        if (report) Failed?.Invoke(reason);
    }

    private async Task HandleCharAsync(char c)
    {
        if (c is '\r' or '\n')
            EndLine();
        else if (c == '>')
        {
            EndLine();
            await HandlePromptAsync();
        }
        else if (c != '\0')
            _line.Append(c);
    }

    private void EndLine()
    {
        string line = _line.ToString().Trim();
        _line.Clear();
        if (line.Length == 0) return;

        bool monitoring;
        lock (_gate)
        {
            monitoring = _monitoring;
            if (!monitoring || !CanFrame.TryParse(line, out _))
                _reply.Add(line);
        }
        if (monitoring && CanFrame.TryParse(line, out CanFrame? frame))
            FrameReceived?.Invoke(frame!);
    }

    private async Task HandlePromptAsync()
    {
        TaskCompletionSource<List<string>>? pending;
        List<string> reply;
        bool monitoring;
        lock (_gate)
        {
            pending = _pending;
            _pending = null;
            reply = _reply;
            _reply = [];
            monitoring = _monitoring;
        }

        if (pending is not null)
        {
            pending.TrySetResult(reply);
            return;
        }
        if (!monitoring) return;

        // A prompt while listening means the adapter stopped by itself.
        if (reply.Contains("BUFFER FULL"))
        {
            BufferOverflowed?.Invoke();
            await WriteAsync("STM\r");
            return;
        }
        lock (_gate) _monitoring = false;
        Failed?.Invoke("The adapter stopped listening: " +
            (reply.Count > 0 ? string.Join(" ", reply) : "no reason given"));
    }
}
