using System.Globalization;

namespace OdbLink.Core;

/// <summary>
/// One value inside a frame. Bit 0 is the lowest bit of the first data
/// byte, and the value is little-endian. When PositiveBit is set, the value
/// is negative while that bit is 0.
/// </summary>
public sealed record CanSignal(
    uint Id, string Name, int StartBit, int Length,
    double Scale, double Offset, string Unit, int? PositiveBit = null)
{
    /// <summary>Returns null when the frame is too short.</summary>
    public double? Decode(byte[] data)
    {
        if (StartBit + Length > data.Length * 8) return null;
        ulong bits = 0;
        for (int i = 0; i < data.Length; i++)
            bits |= (ulong)data[i] << (8 * i);
        ulong raw = (bits >> StartBit) & ((1UL << Length) - 1);
        double value = raw * Scale + Offset;
        bool negative = PositiveBit is int bit && ((bits >> bit) & 1) == 0;
        return negative ? -value : value;
    }
}

/// <summary>
/// Values for the Porsche 981. Kris at planetkris.com found them on a 718:
/// https://planetkris.com/porsche-718-cayman-can-bus-track-day-data/
/// Nate Tempest checked them on a 981 GT4 and listed the differences:
/// https://rennlist.com/forums/gt4-spyder/1488348-canbus-telemetry-in-a-gt4-via-obd.html
/// They are on the CAN drive bus at 500 kbps, which does not reach the OBD
/// port. The 718 manual gear, speed, and oil pressure are wrong on a 981,
/// so they are not in this table.
/// </summary>
public static class Porsche981
{
    public static IReadOnlyList<CanSignal> Signals { get; } =
    [
        new(0x086, "Steering angle", 16, 13, 0.1, 0, "°", 29),
        // The 981 post does not mention steering speed, yaw rate,
        // acceleration, PDK gear, manifold pressure, or odometer.
        new(0x086, "Steering speed", 31, 9, 5, 0, "°/s"),
        new(0x101, "Yaw rate", 40, 14, 0.01, 0, "°/s"),
        new(0x101, "Lateral", 16, 8, 0.01, -1.27, "g"),
        new(0x101, "Longitudinal", 24, 10, 0.03125, -16, "m/s²"),
        // 8 is reverse. The page counts bits from the other end here, so
        // its bit 28 is bit 24 in this table.
        new(0x102, "Gear (PDK)", 24, 4, 1, 0, ""),
        new(0x103, "Wheel FL", 16, 12, 0.103, 0, "km/h"),
        new(0x103, "FR", 28, 12, 0.103, 0, "km/h"),
        new(0x103, "RL", 40, 12, 0.103, 0, "km/h"),
        new(0x103, "RR", 52, 12, 0.103, 0, "km/h"),
        new(0x104, "Clutch", 32, 8, 0.5, -12.5, "%"),
        new(0x105, "Engine", 16, 16, 0.25, 0, "rpm"),
        new(0x105, "Throttle", 48, 8, 0.4, 0, "%"),
        new(0x106, "Brake pressure", 16, 10, 0.3, -30, "bar"),
        new(0x107, "Manifold pressure", 39, 9, 0.01, 0, "bar"),
        new(0x640, "Oil", 16, 8, 1, -60, "°C"),
        new(0x640, "Coolant", 24, 8, 0.75, -48, "°C"),
        new(0x640, "Intake", 8, 8, 0.75, -48, "°C"),
        new(0x6B2, "Odometer", 8, 20, 1, 0, "km"),
        new(0x6B7, "Fuel", 40, 7, 1, 0, "L"),
        new(0x6B7, "Outside", 56, 8, 0.5, -50, "°C"),
    ];

    /// <summary>One pass filter for each ID in the table.</summary>
    public static IReadOnlyList<CanFilter> Filters { get; } =
        Signals.Select(s => s.Id).Distinct()
            .Select(id => new CanFilter(FilterKind.Pass, id, 0x7FF, false))
            .ToList();

    /// <summary>
    /// Names the values a filter covers. A filter that is not for exactly
    /// one ID in the table keeps its ID and mask.
    /// </summary>
    public static string Label(CanFilter filter)
    {
        if (filter.IsExtended || filter.Mask != 0x7FF)
            return filter.ToString();
        string names = string.Join(", ",
            Signals.Where(s => s.Id == filter.Id).Select(s => s.Name));
        if (names.Length == 0) return filter.ToString();
        string prefix = filter.Kind == FilterKind.Block ? "Block " : "";
        return $"{prefix}{names} ({filter.Id:X3})";
    }

    /// <summary>Returns an empty string for an ID not in the table.</summary>
    public static string Describe(CanFrame frame)
    {
        if (frame.IsExtended) return "";
        var parts = new List<string>();
        foreach (CanSignal signal in Signals)
            if (signal.Id == frame.Id &&
                signal.Decode(frame.Data) is double value)
                parts.Add(string.Create(CultureInfo.InvariantCulture,
                    $"{signal.Name} {value:0.##} {signal.Unit}").TrimEnd());
        return string.Join(", ", parts);
    }
}
