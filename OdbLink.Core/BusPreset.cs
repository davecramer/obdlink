namespace OdbLink.Core;

/// <summary>
/// Raw CAN (ISO 11898) protocols from the OBDLink manual. The bit count in
/// the manual is for sending. Each preset receives 11-bit and 29-bit IDs.
/// </summary>
public sealed record BusPreset(string Name, int Protocol, int? BaudRate = null)
{
    public static IReadOnlyList<BusPreset> All { get; } =
    [
        new("High speed CAN, 500 kbps", 31),
        new("High speed CAN, 250 kbps", 31, 250000),
        new("Medium speed CAN, 125 kbps (pins 3 and 11)", 51),
        new("Single wire CAN, 33.3 kbps (pin 1)", 61),
    ];

    public override string ToString() => Name;
}
