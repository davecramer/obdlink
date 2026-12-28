using System.Globalization;

namespace OdbLink.Core;

public enum FilterKind { Pass, Block }

public sealed record CanFilter(
    FilterKind Kind, uint Id, uint Mask, bool IsExtended)
{
    /// <summary>
    /// Up to 3 hex digits is an 11-bit ID. 4 to 8 digits is a 29-bit ID.
    /// An empty mask means the ID must match exactly.
    /// </summary>
    public static CanFilter Parse(FilterKind kind, string id, string? mask)
    {
        id = id.Trim();
        bool extended = id.Length > 3;
        uint max = extended ? 0x1FFFFFFFu : 0x7FFu;
        uint idValue = ParseHex(id, "ID", max);
        uint maskValue = string.IsNullOrWhiteSpace(mask)
            ? max
            : ParseHex(mask.Trim(), "Mask", max);
        return new CanFilter(kind, idValue, maskValue, extended);
    }

    /// <summary>The adapter command that adds this filter.</summary>
    public string Command
    {
        get
        {
            string verb = Kind == FilterKind.Pass ? "STFPA" : "STFBA";
            // The adapter compares the first bytes of the frame, and an
            // 11-bit ID fills 2 bytes. A 29-bit ID fills 4.
            string format = IsExtended ? "X8" : "X4";
            return $"{verb} {Id.ToString(format)},{Mask.ToString(format)}";
        }
    }

    public override string ToString()
    {
        string format = IsExtended ? "X8" : "X3";
        return $"{Kind} {Id.ToString(format)} mask {Mask.ToString(format)}";
    }

    private static uint ParseHex(string text, string name, uint max)
    {
        if (!uint.TryParse(text, NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out uint value))
            throw new FormatException($"{name} must be a hex number.");
        if (value > max)
            throw new FormatException($"{name} must be {max:X} or less.");
        return value;
    }
}
