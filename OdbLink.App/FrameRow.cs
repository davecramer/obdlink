using System.ComponentModel;
using OdbLink.Core;

namespace OdbLink.App;

/// <summary>One line of the table: the latest frame for one CAN ID.</summary>
public sealed class FrameRow(CanFrame frame) : INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs AllProperties = new("");

    public event PropertyChangedEventHandler? PropertyChanged;

    // 11-bit IDs sort ahead of 29-bit IDs.
    public ulong SortKey { get; } = KeyOf(frame);
    public string Id { get; } =
        frame.Id.ToString(frame.IsExtended ? "X8" : "X3");
    public string Data { get; private set; } = "";
    public string Values { get; private set; } = "";
    public string Count { get; private set; } = "";
    public string Age { get; private set; } = "";

    public static ulong KeyOf(CanFrame frame) =>
        frame.Id | (frame.IsExtended ? 1UL << 32 : 0);

    public void Update(CanFrame latest, long count, TimeSpan age)
    {
        Data = BitConverter.ToString(latest.Data).Replace('-', ' ');
        Values = Porsche981.Describe(latest);
        Count = count.ToString();
        Age = $"{age.TotalSeconds:F1} s";
        PropertyChanged?.Invoke(this, AllProperties);
    }
}
