using System.Collections.Concurrent;
using System.Text;
using System.Threading.Channels;
using OdbLink.Core;

namespace OdbLink.Tests;

public class SessionTests
{
    private static readonly BusPreset Bus = BusPreset.All[0];
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task SendsFiltersThenListens()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);
        CanFilter filter = CanFilter.Parse(FilterKind.Pass, "7E8", "");

        await session.StartAsync(Bus, [filter]);

        string[] sent = link.Commands.ToArray();
        Assert.Contains("STP 31", sent);
        Assert.Contains("STCMM 0", sent);
        Assert.DoesNotContain("STFPA 0000,0000", sent);
        Assert.Equal(["STFAC", "STFPA 07E8,07FF", "STM"], sent[^3..]);
    }

    [Fact]
    public async Task BlockFilterAloneStillPassesOtherFrames()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);
        CanFilter filter = CanFilter.Parse(FilterKind.Block, "0C9", "");

        await session.StartAsync(Bus, [filter]);

        Assert.Equal(["STFPA 0000,0000", "STFBA 00C9,07FF", "STM"],
            link.Commands.ToArray()[^3..]);
    }

    [Fact]
    public async Task ReportsFramesSplitAcrossReads()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);
        var got = new TaskCompletionSource<CanFrame>();
        session.FrameReceived += f => got.TrySetResult(f);
        await session.StartAsync(Bus, []);

        link.Print("7E80341");
        link.Print("0C\r");

        CanFrame frame = await got.Task.WaitAsync(Wait);
        Assert.Equal(0x7E8u, frame.Id);
        Assert.Equal("03410C", Convert.ToHexString(frame.Data));
    }

    [Fact]
    public async Task RestartsAfterBufferFull()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);
        var overflow = new TaskCompletionSource();
        var got = new TaskCompletionSource<CanFrame>();
        session.BufferOverflowed += () => overflow.TrySetResult();
        session.FrameReceived += f => got.TrySetResult(f);
        await session.StartAsync(Bus, []);

        link.Print("BUFFER FULL\r\r>");
        await overflow.Task.WaitAsync(Wait);
        link.Print("0C901\r");

        await got.Task.WaitAsync(Wait);
        Assert.Equal(2, link.Commands.Count(c => c == "STM"));
    }

    [Fact]
    public async Task ReportsBusError()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);
        var failed = new TaskCompletionSource<string>();
        session.Failed += m => failed.TrySetResult(m);
        await session.StartAsync(Bus, []);

        link.Print("CAN ERROR\r\r>");

        Assert.Contains("CAN ERROR", await failed.Task.WaitAsync(Wait));
    }

    [Fact]
    public async Task ReportsTooManyFilters()
    {
        var link = new FakeAdapter { FilterReply = "OUT OF MEMORY" };
        using var session = new AdapterSession(link, TimeSpan.Zero);
        CanFilter filter = CanFilter.Parse(FilterKind.Pass, "7E8", "");

        var ex = await Assert.ThrowsAsync<AdapterException>(
            () => session.StartAsync(Bus, [filter]));

        Assert.Contains("OUT OF MEMORY", ex.Message);
    }

    [Fact]
    public async Task StopsAndStartsAgain()
    {
        var link = new FakeAdapter();
        using var session = new AdapterSession(link, TimeSpan.Zero);

        await session.StartAsync(Bus, []);
        await session.StopAsync();
        await session.StartAsync(Bus, []);

        Assert.Equal(2, link.Commands.Count(c => c == "STM"));
    }

    /// <summary>Answers commands the way the manual describes.</summary>
    private sealed class FakeAdapter : IAdapterLink
    {
        private readonly Channel<byte[]> _output =
            Channel.CreateUnbounded<byte[]>();
        private bool _listening;

        public ConcurrentQueue<string> Commands { get; } = new();
        public string FilterReply { get; init; } = "OK";

        public void Print(string text)
        {
            if (text.EndsWith('>')) _listening = false;
            _output.Writer.TryWrite(Encoding.ASCII.GetBytes(text));
        }

        public async Task<int> ReadAsync(byte[] buffer)
        {
            if (!await _output.Reader.WaitToReadAsync()) return 0;
            _output.Reader.TryRead(out byte[]? data);
            data!.CopyTo(buffer, 0);
            return data.Length;
        }

        public Task WriteAsync(byte[] data)
        {
            string text = Encoding.ASCII.GetString(data);
            if (_listening)
            {
                Print("STOPPED\r\r>");
                return Task.CompletedTask;
            }
            string command = text.Trim();
            if (command.Length == 0) return Task.CompletedTask;
            Commands.Enqueue(command);
            if (command == "STM") _listening = true;
            else if (command.StartsWith("STFPA")) Print($"{FilterReply}\r\r>");
            else Print("OK\r\r>");
            return Task.CompletedTask;
        }

        public void Dispose() => _output.Writer.TryComplete();
    }
}
