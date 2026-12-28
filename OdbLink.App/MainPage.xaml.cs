using System.Collections.ObjectModel;
using System.Diagnostics;
using OdbLink.Core;

namespace OdbLink.App;

public partial class MainPage : ContentPage
{
    public static string FixedFont { get; } =
        OperatingSystem.IsWindows() ? "Consolas" : "monospace";

    private readonly List<CanFilter> _filters = [];
    private readonly ObservableCollection<FrameRow> _rows = [];
    private readonly Dictionary<ulong, FrameRow> _rowsByKey = [];

    // The reader thread fills this and the window timer reads it. Showing
    // each frame as it arrives would be too much work for the window.
    private readonly Dictionary<ulong, Latest> _latest = [];

    private AdapterSession? _session;
    private int _overflows;
    private bool _loaded;

    private readonly record struct Latest(
        CanFrame Frame, long Count, long Time);

    public MainPage()
    {
        InitializeComponent();
        BusPicker.ItemsSource = BusPreset.All.ToList();
        BusPicker.SelectedIndex = 0;
        KindPicker.ItemsSource = Enum.GetValues<FilterKind>();
        KindPicker.SelectedIndex = 0;
        FrameList.ItemsSource = _rows;

        IDispatcherTimer timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(200);
        timer.Tick += (_, _) => ShowLatestFrames();
        timer.Start();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        await RunAsync(RefreshPortsAsync);
    }

    private async void OnRefreshClicked(object? sender, EventArgs e) =>
        await RunAsync(RefreshPortsAsync);

    private async void OnConnectClicked(object? sender, EventArgs e) =>
        await RunAsync(_session is null ? ConnectAsync : DisconnectAsync);

    private async void OnAddFilterClicked(object? sender, EventArgs e) =>
        await RunAsync(async () =>
        {
            CanFilter filter = CanFilter.Parse(
                (FilterKind)KindPicker.SelectedItem,
                IdEntry.Text ?? "", MaskEntry.Text);
            if (_filters.Contains(filter)) return;
            _filters.Add(filter);
            IdEntry.Text = MaskEntry.Text = "";
            await ApplyFiltersAsync();
        });

    private async void OnAddPorscheClicked(object? sender, EventArgs e) =>
        await RunAsync(async () =>
        {
            _filters.AddRange(Porsche981.Filters.Except(_filters));
            await ApplyFiltersAsync();
        });

    private async Task RefreshPortsAsync()
    {
        string? address = (PortPicker.SelectedItem as AdapterPort)?.Address;
        List<AdapterPort> ports = [.. await AdapterPorts.ListAsync()];
        PortPicker.ItemsSource = ports;
        PortPicker.SelectedItem = ports.Find(p => p.Address == address)
            ?? ports.Find(p => p.Name.StartsWith("OBDLink"));
        StatusLabel.Text = ports.Count > 0
            ? "Choose the adapter, then connect."
            : "Pair the adapter in the Bluetooth settings, then refresh.";
    }

    private async Task ConnectAsync()
    {
        if (PortPicker.SelectedItem is not AdapterPort port)
            throw new InvalidOperationException("Choose the adapter first.");

        StatusLabel.Text = $"Connecting to {port}...";
        var session = new AdapterSession(await AdapterPorts.OpenAsync(port));
        _session = session;
        session.FrameReceived += OnFrame;
        session.BufferOverflowed += () =>
            Interlocked.Increment(ref _overflows);
        session.Failed += message => Dispatcher.Dispatch(() =>
        {
            if (_session != session) return;
            CloseSession();
            StatusLabel.Text = message;
            UpdateControls(busy: false);
        });
        await StartListeningAsync(session);
    }

    private async Task DisconnectAsync()
    {
        try
        {
            await _session!.StopAsync();
        }
        finally
        {
            CloseSession();
        }
        StatusLabel.Text = "Not connected.";
    }

    private async Task ApplyFiltersAsync()
    {
        ShowFilters();
        if (_session is not { } session) return;
        StatusLabel.Text = "Changing filters...";
        await session.StopAsync();
        await StartListeningAsync(session);
    }

    private async Task StartListeningAsync(AdapterSession session)
    {
        lock (_latest) _latest.Clear();
        _rows.Clear();
        _rowsByKey.Clear();
        Interlocked.Exchange(ref _overflows, 0);
        await session.StartAsync((BusPreset)BusPicker.SelectedItem, _filters);
        StatusLabel.Text = "Listening.";
    }

    private void CloseSession()
    {
        _session?.Dispose();
        _session = null;
    }

    /// <summary>
    /// Runs one action at a time with the controls disabled, and shows the
    /// error if it fails.
    /// </summary>
    private async Task RunAsync(Func<Task> action)
    {
        UpdateControls(busy: true);
        try
        {
            await action();
        }
        catch (FormatException ex)
        {
            StatusLabel.Text = ex.Message;
        }
        catch (Exception ex)
        {
            CloseSession();
            StatusLabel.Text = ex.Message;
        }
        UpdateControls(busy: false);
    }

    private void UpdateControls(bool busy)
    {
        bool connected = _session is not null;
        ConnectButton.Text = connected ? "Disconnect" : "Connect";
        ConnectButton.IsEnabled = !busy;
        RefreshButton.IsEnabled = !busy && !connected;
        PortPicker.IsEnabled = !busy && !connected;
        BusPicker.IsEnabled = !busy && !connected;
        AddButton.IsEnabled = !busy;
        PorscheButton.IsEnabled = !busy;
        IdEntry.IsEnabled = !busy;
        MaskEntry.IsEnabled = !busy;
        FilterList.IsEnabled = !busy;
    }

    private void ShowFilters()
    {
        FilterList.Clear();
        foreach (CanFilter filter in _filters)
        {
            var button = new Button
            {
                Text = $"{Porsche981.Label(filter)}  ✕",
                Margin = new Thickness(0, 4, 8, 0),
            };
            button.Clicked += async (_, _) => await RunAsync(async () =>
            {
                _filters.Remove(filter);
                await ApplyFiltersAsync();
            });
            FilterList.Add(button);
        }
    }

    private void OnFrame(CanFrame frame)
    {
        ulong key = FrameRow.KeyOf(frame);
        lock (_latest)
        {
            long count = _latest.TryGetValue(key, out Latest last)
                ? last.Count + 1 : 1;
            _latest[key] = new Latest(frame, count, Stopwatch.GetTimestamp());
        }
    }

    private void ShowLatestFrames()
    {
        if (_session is null) return;
        KeyValuePair<ulong, Latest>[] latest;
        lock (_latest) latest = [.. _latest];

        foreach ((ulong key, Latest item) in latest)
        {
            if (!_rowsByKey.TryGetValue(key, out FrameRow? row))
            {
                row = new FrameRow(item.Frame);
                _rowsByKey[key] = row;
                int index = 0;
                while (index < _rows.Count && _rows[index].SortKey < key)
                    index++;
                _rows.Insert(index, row);
            }
            row.Update(item.Frame, item.Count,
                Stopwatch.GetElapsedTime(item.Time));
        }

        int overflows = Volatile.Read(ref _overflows);
        if (overflows > 0)
            StatusLabel.Text = "Listening. The adapter lost frames " +
                $"{overflows} times. Add filters to get less data.";
    }
}
